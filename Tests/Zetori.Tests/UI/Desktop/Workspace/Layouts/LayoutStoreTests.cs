// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Xunit;
using Zetori.UI.Desktop.Workspace.Docking;
using Zetori.UI.Desktop.Workspace.Layouts;

namespace Zetori.Tests.UI.Desktop.Workspace.Layouts
{
    public sealed class LayoutStoreTests
    {
        private static void WithFile(Action<string> test, params string[] rows)
        {
            string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                if (rows.Length > 0) File.WriteAllLines(path, rows);
                test(path);
            }
            finally { File.Delete(path); }
        }

        private static void Rewrite(LayoutStore store)
        {
            store.Store("extra", 1, 1, true);
            store.Remove("extra");
            store.Save();
        }

        [Fact]
        public void EveryRowIsWrittenBackAsItWas()
        {
            string[] rows =
            {
                "@name\tCombat",
                "stats\t8\t8\tTrue",
                "log\t100008\t100008\tFalse",
                "@panel\tmap\tclosed=true",
                "@panel\tstats\tpinned=true\tfree=420.5,96\twidth=240\theight=310\thost=\torder=2\tselected=map",
                "@column\tleft\t1\t220",
                "@column\tright\t0\t300.5",
                "@future\tpage\tsize=3"
            };
            WithFile(path =>
            {
                Rewrite(new LayoutStore(path));
                Assert.Equal(rows, File.ReadAllLines(path));
            }, rows);
        }

        [Fact]
        public void ABadValueIsIgnoredOnItsOwn() => WithFile(path =>
        {
            var store = new LayoutStore(path);
            Assert.True(store.TryRecord("map", out LayoutRecord record));
            Assert.Equal((true, true, (float?)null, (float?)null), (record.Closed, record.Pinned, record.Width, record.Height));
            Assert.Null(record.Free);
            Assert.Null(record.Host);
            Assert.Null(record.Order);
            Assert.False(store.TryRecord("log", out _));
            Assert.Equal(0, store.ColumnWidth(DockSide.Left, 1));
            Assert.Equal(260, store.ColumnWidth(DockSide.Right, 2));
            string[] before = File.ReadAllLines(path);
            Rewrite(store);
            Assert.Equal(before, File.ReadAllLines(path));
        }, "@panel\tmap\tclosed=true\twidth=oops\theight=NaN\tfree=1\thost=not an ID\torder=-1\tpinned=true",
            "@column\tright\t2\t260", "@panel\tlog\tTrue", "@column\tleft\t1\toops", "@column\tleft\t-1\t200", "@column\tup\t1\t200");

        [Fact]
        public void NumbersIgnoreTheSystemLanguage()
        {
            CultureInfo original = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                WithFile(path =>
                {
                    var store = new LayoutStore(path);
                    Assert.True(store.TryRecord("map", out LayoutRecord record));
                    Assert.Equal((420f, 96.5f), record.Free);
                    store.SetRecord("map", new LayoutRecord { Free = (1.5f, 2), Width = 200.25f });
                    store.SetColumnWidth(DockSide.Left, 0, 180.5f);
                    store.Save();
                    Assert.Equal(new[] { "@panel\tmap\tfree=1.5,2\twidth=200.25", "@column\tleft\t0\t180.5" }, File.ReadAllLines(path));
                }, "@panel\tmap\tfree=420,96.5");
            }
            finally { CultureInfo.CurrentCulture = original; }
        }

        [Fact]
        public void NothingLeftToSayRemovesTheRow() => WithFile(path =>
        {
            var store = new LayoutStore(path);
            store.SetRecord("map", new LayoutRecord());
            store.SetColumnWidth(DockSide.Left, 1, 0);
            store.Save();
            Assert.Equal(new[] { "map\t8\t8\tTrue" }, File.ReadAllLines(path));
        }, "map\t8\t8\tTrue", "@panel\tmap\tclosed=true", "@column\tleft\t1\t220");

        [Fact]
        public void AnEmptySizeMeansTheDefault()
        {
            Assert.True(LayoutRecord.TryParse(new[] { "@panel", "map", "width=", "height=", "host=" }, out string id, out LayoutRecord record));
            Assert.Equal("map", id);
            var standard = new PanelSnapshot { Width = 300, Height = 400, Host = "stats", Selected = "map" };
            PanelSnapshot state = record.Over(standard, 160);
            Assert.Equal((160f, (float?)null, ""), (state.Width, state.Height, state.Host));
            Assert.Equal("@panel\tmap\twidth=\theight=\thost=", record.Format("map"));
        }

        [Fact]
        public void RecordsHoldOnlyWhatDiffers()
        {
            var standard = new PanelSnapshot { Width = 160, Height = 300, Host = "", Selected = "map", Pinned = true };
            Assert.True(LayoutRecord.From(standard, standard).IsEmpty);
            PanelSnapshot now = standard;
            (now.Pinned, now.Height, now.Host, now.Order) = (false, null, "stats", 2);
            LayoutRecord record = LayoutRecord.From(now, standard);
            Assert.Equal("@panel\tmap\tpinned=false\theight=\thost=stats\torder=2", record.Format("map"));
            Assert.Equal(now, record.Over(standard, 160));
            Assert.Equal("@panel\tmap\tclosed=false\tpinned=true\twidth=160\theight=300\thost=\torder=0\tselected=map",
                LayoutRecord.From(standard, null).Format("map"));
        }

        [Fact]
        public void PositionsSurviveARoundTripAndForgettingOneKeepsTheOthers() => WithFile(path =>
        {
            var store = new LayoutStore(path);
            store.Store("settings", 9.25f, 11.75f, false);
            store.Store("map", 5, 6, true);
            store.Save();
            File.AppendAllText(path, "settings\tInfinity\t0\ttrue\nother\tNaN\t0\tfalse\n");
            var next = new LayoutStore(path);
            next.Remove("map");
            next.Save();
            var saved = new LayoutStore(path);
            Assert.Equal((9.25f, 11.75f, false), saved.Restore("settings", 0, 0));
            Assert.Equal((0f, 1f, true), saved.Restore("map", 0, 1));
            Assert.Equal((8f, 9f, true), saved.Restore("other", 8, 9));
        });
    }
}

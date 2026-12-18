// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;

namespace Zetori.Tests.UI.Desktop
{
    public sealed class PanelRenderContextTests
    {
        [Fact]
        public void DeferredWindowCallbacksKeepTheirOwnSurfaceAndContentAcrossGuiPasses()
        {
            var context = new PanelRenderContext<List<string>>();
            var home = new List<string>();
            var replay = new List<string>();
            var window = new List<string>();
            var drawHome = context.Bind(home, surface => surface.Add("Join"));
            var drawReplay = context.Bind(replay, surface => surface.Add("Play"));

            Assert.Null(context.Current);
            drawReplay(window);
            drawHome(window);
            drawHome(window);
            drawReplay(window);

            Assert.Equal(new[] { "Join", "Join" }, home);
            Assert.Equal(new[] { "Play", "Play" }, replay);
            Assert.Empty(window);
            Assert.Null(context.Current);
        }

        [Fact]
        public void NestedAndFailedDrawsRestoreBothTheAdapterAndNativeSurface()
        {
            var context = new PanelRenderContext<object>();
            var outer = new object();
            var outerSource = new object();
            var inner = new object();
            var innerSource = new object();
            var drawInner = context.Bind(inner, adapter =>
            {
                Assert.Same(inner, adapter);
                Assert.Same(innerSource, context.Source);
                throw new InvalidOperationException();
            });
            var drawOuter = context.Bind(outer, adapter =>
            {
                Assert.Same(outer, adapter);
                Assert.Same(outerSource, context.Source);
                Assert.Throws<InvalidOperationException>(() => drawInner(innerSource));
                Assert.Same(outer, context.Current);
                Assert.Same(outerSource, context.Source);
            });

            drawOuter(outerSource);
            Assert.Null(context.Current);
            Assert.Null(context.Source);
        }

        [Fact]
        public void PromptContextIsScopedToContentAndMarkersOnlyAffectHeaders()
        {
            var context = new PanelRenderContext<object>();
            var prompt = new object();
            context.SetMarked("Replay", true);
            var render = context.Bind(prompt, surface =>
            {
                Assert.Same(prompt, surface);
                Assert.Same(prompt, context.Current);
                Assert.Equal("Replay", context.Display("Replay"));
                throw new InvalidOperationException();
            });

            Assert.Equal("• Replay", context.Display("Replay"));
            Assert.Throws<InvalidOperationException>(() => render(new object()));
            Assert.Null(context.Current);
            Assert.Equal("• Replay", context.Display("Replay"));
            context.SetMarked("Replay", false);
            Assert.Equal("Replay", context.Display("Replay"));
        }
    }
}

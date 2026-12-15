// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop
{
    internal sealed class Binding<T>
    {
        private readonly EditHistory history;
        private readonly Func<T> read;
        private readonly Action<T> write;

        public Binding(EditHistory history, Func<T> read, Action<T> write)
        {
            this.history = history ?? throw new ArgumentNullException(nameof(history));
            this.read = read ?? throw new ArgumentNullException(nameof(read));
            this.write = write ?? throw new ArgumentNullException(nameof(write));
        }

        public T Value
        {
            get => read();
            set
            {
                T current = read();
                if (!EqualityComparer<T>.Default.Equals(current, value)) Change(current, value);
            }
        }

        private void Change(T before, T after) => history.Execute(() => write(after), () => write(before));
    }
}

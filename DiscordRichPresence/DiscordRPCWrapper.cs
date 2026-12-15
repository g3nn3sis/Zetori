// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using Zetori.Base;

namespace Zetori.DiscordRichPresence
{
    internal sealed class DiscordRPCWrapper : IDisposable
    {
        private const string AssemblyResource = "Zetori.DiscordRPC.dll";
        private const string ClientType = "Zetori.Tools.DiscordRPC.PresenceClient";

        private readonly IDisposable client;
        private readonly Func<bool> connected;
        private readonly Action<string, string, string, string, string?, int, int, string[], string[]> setPresence;
        private readonly Action clearPresence;

        private DiscordRPCWrapper(IDisposable client)
        {
            this.client = client;
            connected = Bind<Func<bool>>("get_IsConnected");
            setPresence = Bind<Action<string, string, string, string, string?, int, int, string[], string[]>>("SetPresence");
            clearPresence = Bind<Action>("ClearPresence");
        }

        internal bool IsConnected => connected();

        internal static DiscordRPCWrapper Start(string applicationId, Action<string, string> ready, Action<string> error)
        {
            byte[] bytes = EmbeddedResources.Read(AssemblyResource) ?? throw new FileNotFoundException("The embedded DiscordRPC assembly is missing.", AssemblyResource);
            Assembly assembly = Assembly.Load(bytes);
            Type type = assembly.GetType(ClientType, true);
            var client = (IDisposable)Activator.CreateInstance(type, applicationId, ready, error, (Action<string>)Log.Debug, (Action<string, string>)Log.WarningOnce);
            try
            {
                var wrapper = new DiscordRPCWrapper(client);
                wrapper.Bind<Action>("Initialize")();
                return wrapper;
            }
            catch
            {
                client.Dispose();
                throw;
            }
        }

        internal void SetPresence(string details, string state, string largeImageKey, string largeImageText, string? partyId, int partySize, int partyMax, string[] buttonLabels, string[] buttonUrls) =>
            setPresence(details, state, largeImageKey, largeImageText, partyId, partySize, partyMax, buttonLabels, buttonUrls);

        internal void ClearPresence() => clearPresence();

        public void Dispose() => client.Dispose();

        private T Bind<T>(string method) where T : Delegate => (T)Delegate.CreateDelegate(typeof(T), client, method);
    }
}

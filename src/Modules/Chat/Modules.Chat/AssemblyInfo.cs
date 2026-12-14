using System.Runtime.CompilerServices;
using GhaylShield.Framework.Web.Modules;

[assembly: GhaylModule(typeof(GhaylShield.Modules.Chat.ChatModule), 800)]
[assembly: InternalsVisibleTo("Chat.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]

using System.Runtime.CompilerServices;
using GhaylShield.Framework.Web.Modules;

[assembly: GhaylModule(typeof(GhaylShield.Modules.Notifications.NotificationsModule), 750)]
[assembly: InternalsVisibleTo("Notifications.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]

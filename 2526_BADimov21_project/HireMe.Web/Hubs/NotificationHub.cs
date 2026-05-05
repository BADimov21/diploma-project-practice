using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace HireMe.Web.Hubs;

/// <summary>
/// SignalR hub for real-time system notifications.
/// </summary>
[Authorize]
public class NotificationHub : Hub { }
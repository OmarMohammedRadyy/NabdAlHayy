using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using NabdAlHayy.Web.Models;

namespace NabdAlHayy.Web.Hubs
{
    [Authorize]
    public class OrderHub : Hub
    {
        public async Task JoinStoreGroup(string storeId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Store_{storeId}");
        }

        public async Task LeaveStoreGroup(string storeId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Store_{storeId}");
        }

        public async Task JoinCustomerGroup(string customerId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Customer_{customerId}");
        }

        public async Task LeaveCustomerGroup(string customerId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Customer_{customerId}");
        }

        public async Task JoinDriverGroup(string driverId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Driver_{driverId}");
        }

        public async Task LeaveDriverGroup(string driverId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Driver_{driverId}");
        }

        public async Task JoinAdminGroup()
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "Admin");
        }

        public async Task LeaveAdminGroup()
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, "Admin");
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            // Remove from all groups when disconnected
            await base.OnDisconnectedAsync(exception);
        }
    }
}
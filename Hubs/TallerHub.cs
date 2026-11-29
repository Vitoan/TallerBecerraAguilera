using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace TallerBecerraAguilera.Hubs
{
    [Authorize]
    public class TallerHub : Hub
    {
        public const string GrupoAdministradores = "Administradores";

        public override async Task OnConnectedAsync()
        {
            if (Context.User?.IsInRole("Administrador") == true)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, GrupoAdministradores);
            }

            await base.OnConnectedAsync();
        }
    }
}

using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Repositorios.Interfaces;
using TallerBecerraAguilera.Data;
using TallerBecerraAguilera.Models;

namespace TallerBecerraAguilera.Repositorios
{
    public class UsuarioRepositorio : IUsuarioRepositorio
    {
        public IQueryable<Usuario> Query()
        {
            return _context.Usuario.AsNoTracking();
        }

        private readonly ApplicationDbContext _context;

        public UsuarioRepositorio(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Usuario>> ObtenerTodos()
        {
            return await _context.Usuario.ToListAsync();
        }

        public async Task<Usuario?> ObtenerPorEmail(string email)
        {
            return await _context.Usuario.FirstOrDefaultAsync(u => u.email == email);
        }

        public async Task<Usuario?> ObtenerPorId(int id)
        {
            return await _context.Usuario.FirstOrDefaultAsync(u => u.id == id);
        }

        public async Task Crear(Usuario user)
        {
            _context.Usuario.Add(user);
            await _context.SaveChangesAsync();
        }

        public async Task Actualizar(Usuario user)
        {
            user.updated_at = DateTime.Now;
            _context.Usuario.Update(user);
            await _context.SaveChangesAsync();
        }

        public async Task Eliminar(int id)
        {
            var user = await ObtenerPorId(id);
            if (user != null)
            {
                _context.Usuario.Remove(user);
                await _context.SaveChangesAsync();
            }
        }
    }
}


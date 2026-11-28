using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios.Interfaces;

namespace TallerBecerraAguilera.Controllers.Api
{
    [Route("api/auth")]
    [ApiController]
    public class AuthApiController : ControllerBase
    {
        private readonly IUsuarioRepositorio _repo;
        private readonly PasswordHasher<Usuario> _hasher;
        private readonly IConfiguration _config;

        public AuthApiController(
            IUsuarioRepositorio repo,
            PasswordHasher<Usuario> hasher,
            IConfiguration config)
        {
            _repo = repo;
            _hasher = hasher;
            _config = config;
        }

        public record LoginRequest(string Email, string Password);

        // POST: https://localhost:7129/api/auth/login
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { mensaje = "Debe ingresar email y contraseña." });

            var user = await _repo.ObtenerPorEmail(request.Email);
            if (user == null)
                return Unauthorized(new { mensaje = "Credenciales inválidas." });

            var result = _hasher.VerifyHashedPassword(user, user.password_hash, request.Password);
            if (result == PasswordVerificationResult.Failed)
                return Unauthorized(new { mensaje = "Credenciales inválidas." });

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["TokenAuthentication:SecretKey"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiracion = DateTime.UtcNow.AddHours(2);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.id.ToString()),
                new Claim(ClaimTypes.Name, user.email),
                new Claim(ClaimTypes.Email, user.email),
                new Claim(ClaimTypes.Role, user.rol),
                new Claim("Id", user.id.ToString())
            };

            var token = new JwtSecurityToken(
                issuer: _config["TokenAuthentication:Issuer"],
                audience: _config["TokenAuthentication:Audience"],
                claims: claims,
                expires: expiracion,
                signingCredentials: creds);

            return Ok(new
            {
                token = new JwtSecurityTokenHandler().WriteToken(token),
                email = user.email,
                rol = user.rol,
                expiracion
            });
        }
    }
}

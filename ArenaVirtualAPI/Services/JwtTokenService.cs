using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ArenaVirtualAPI.Models;
using Microsoft.IdentityModel.Tokens;

namespace ArenaVirtualAPI.Services {
    public static class JwtOpcoes {
        public const string Issuer = "ArenaVirtualAPI";
        public const string Audience = "ArenaVirtualApp";

        // A chave vem da variavel de ambiente Jwt__Key (Railway). Nunca fica no codigo.
        public static SymmetricSecurityKey CriarChave(IConfiguration config) {
            var chave = config["Jwt:Key"];
            if (string.IsNullOrWhiteSpace(chave) || chave.Length < 32) {
                throw new InvalidOperationException("Jwt:Key ausente ou curta (minimo 32 caracteres). Defina a variavel Jwt__Key.");
            }
            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave));
        }
    }

    public class JwtTokenService(IConfiguration config) {
        public string GerarToken(Usuario usuario) {
            var claims = new[] {
                new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, usuario.Email ?? string.Empty),
                new Claim("perfil", usuario.Perfil.ToString())
            };

            var credenciais = new SigningCredentials(JwtOpcoes.CriarChave(config), SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: JwtOpcoes.Issuer,
                audience: JwtOpcoes.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: credenciais);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}

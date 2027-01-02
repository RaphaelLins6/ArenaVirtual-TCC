using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ArenaVirtualAPI.DTOs;
using ArenaVirtualAPI.Data;
using ArenaVirtualAPI.Services;
using System.Threading.Tasks;

namespace ArenaVirtualAPI.Controllers {
    // Resposta do login: o usuário mais o hash (só entregue após a senha ser confirmada)
    public class LoginResultDto : UsuarioReadDto {
        public string SenhaHash { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
    }

    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase {
        private readonly ApiDbContext _context;
        private readonly JwtTokenService _jwt;

        public AuthController(ApiDbContext context, JwtTokenService jwt) {
            _context = context;
            _jwt = jwt;
        }

        [HttpPost("login")]
        public async Task<ActionResult<LoginResultDto>> Login([FromBody] LoginDto dto) {
            var user = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (user == null) return Unauthorized("Credenciais inválidas.");

            bool ok;
            try {
                ok = BCrypt.Net.BCrypt.Verify(dto.Senha, user.SenhaHash);
            } catch {
                // Hash inválido no banco (ex.: "not_available") ou senha nula
                ok = false;
            }
            if (!ok) return Unauthorized("Credenciais inválidas.");

            // senha confirmada acima: devolve o usuário e o hash, só para este login
            return Ok(new LoginResultDto {
                Id = user.Id,
                Nome = user.Nome,
                Email = user.Email,

                // CORREÇÃO: Converte o TipoPerfil para string
                Perfil = user.Perfil.ToString(),

                ImagemPath = user.ImagemPath,
                Localizacao = user.Localizacao,
                Telefone = user.Telefone,
                LinkRedeSocial = user.LinkRedeSocial,
                DataNascimento = user.DataNascimento,

                // CORREÇÃO: Converte o GeneroEnum para string
                Genero = user.Genero,

                NomeEmpresa = user.NomeEmpresa,
                CNPJ = user.CNPJ,
                Peso = user.Peso,
                Altura = user.Altura,
                FaixaOrcamentoPatrocinio = user.FaixaOrcamentoPatrocinio,

                // CORREÇÃO: Usa a propriedade TimeClientAppId
                TimeClientAppId = user.TimeClientAppId ?? Guid.Empty,
                SenhaHash = user.SenhaHash,
                Token = _jwt.GerarToken(user)
            });
        }
    }
}
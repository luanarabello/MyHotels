using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using RESTfulAPI.Data;

namespace RESTfulAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private const string RoleCliente = "Cliente";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IConfiguration _configuration;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _configuration = configuration;
    }

    // Regista um novo cliente no estado "Pendente" (aguarda aprovação no Backoffice).
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegistoClienteDto dto)
    {
        var email = dto.Email.Trim();
        var existente = await _userManager.FindByEmailAsync(email);
        if (existente is not null)
        {
            return BadRequest(new AuthResponseDto
            {
                Sucesso = false,
                Mensagem = "Já existe uma conta registada com esse email."
            });
        }

        var novoUtilizador = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = false,
            Nome = dto.Nome.Trim(),
            Apelido = string.IsNullOrWhiteSpace(dto.Apelido) ? null : dto.Apelido.Trim(),
            NIF = dto.NIF.Trim(),
            Morada = string.IsNullOrWhiteSpace(dto.Morada) ? null : dto.Morada.Trim(),
            Localidade = string.IsNullOrWhiteSpace(dto.Localidade) ? null : dto.Localidade.Trim(),
            Estado = "Pendente",
            DataRegisto = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(novoUtilizador, dto.Password);
        if (!createResult.Succeeded)
        {
            return BadRequest(new AuthResponseDto
            {
                Sucesso = false,
                Mensagem = string.Join(" ", createResult.Errors.Select(e => e.Description))
            });
        }

        if (!await _roleManager.RoleExistsAsync(RoleCliente))
        {
            await _roleManager.CreateAsync(new IdentityRole(RoleCliente));
        }

        await _userManager.AddToRoleAsync(novoUtilizador, RoleCliente);

        return StatusCode(StatusCodes.Status201Created, new AuthResponseDto
        {
            Sucesso = true,
            Mensagem = "Registo efetuado com sucesso! A sua conta encontra-se pendente de aprovação.",
            Email = novoUtilizador.Email,
            Nome = $"{novoUtilizador.Nome} {novoUtilizador.Apelido}".Trim(),
            Roles = new List<string> { RoleCliente }
        });
    }

    // Autentica um utilizador ativo e devolve um Token JWT com as suas roles.
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginDto dto)
    {
        var email = dto.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);

        // verifica email e senha na bd
        if (user is null || !await _userManager.CheckPasswordAsync(user, dto.Password))
        {
            return Unauthorized(new AuthResponseDto
            {
                Sucesso = false,
                Mensagem = "Email ou palavra-passe inválidos."
            });
        }
        // verifica se ta pendente
        if (string.Equals(user.Estado, "Pendente", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new AuthResponseDto
            {
                Sucesso = false,
                Mensagem = "A sua conta ainda está pendente de aprovação."
            });
        }
        // verifica se está inativo
        if (!string.Equals(user.Estado, "Ativo", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new AuthResponseDto
            {
                Sucesso = false,
                Mensagem = "A sua conta encontra-se inativa."
            });
        }
        // roles, validação de perfil Cliente (Secção 8 do enunciado), token jwt e resposta 200
        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        if (!roles.Any(r => string.Equals(r, RoleCliente, StringComparison.OrdinalIgnoreCase)))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new AuthResponseDto
            {
                Sucesso = false,
                Mensagem = "Esta aplicação é exclusiva para clientes. Administradores e funcionários devem aceder pelo Backoffice."
            });
        }

        var nomeCompleto = $"{user.Nome} {user.Apelido}".Trim();
        var token = GerarTokenJwt(user, nomeCompleto, roles);

        return Ok(new AuthResponseDto
        {
            Sucesso = true,
            Mensagem = "Autenticação efetuada com sucesso.",
            Token = token,
            Email = user.Email,
            Nome = nomeCompleto,
            Roles = roles
        });
    }

    // devolve os dados do utilizador autenticado a partir do Token JWT
    [HttpGet("me")]
    [Authorize]
    public ActionResult<object> Me()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = User.FindFirstValue(ClaimTypes.Email);
        var nome = User.FindFirstValue(ClaimTypes.Name);
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();

        return Ok(new { Id = id, Email = email, Nome = nome, Roles = roles });
    }

    private string GerarTokenJwt(ApplicationUser user, string nomeCompleto, List<string> roles)
    {
        var jwtKey = _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Configuração 'Jwt:Key' em falta.");
        var issuer = _configuration["Jwt:Issuer"];
        var audience = _configuration["Jwt:Audience"];

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Name, nomeCompleto),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public class LoginDto
{
    [Required(ErrorMessage = "Indique o email.")]
    [EmailAddress(ErrorMessage = "Email inválido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Indique a palavra-passe.")]
    public string Password { get; set; } = string.Empty;
}

public class RegistoClienteDto
{
    [Required(ErrorMessage = "Indique o nome.")]
    [StringLength(100, ErrorMessage = "O nome não pode ter mais de {1} caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "O apelido não pode ter mais de {1} caracteres.")]
    public string? Apelido { get; set; }

    [Required(ErrorMessage = "Indique o NIF.")]
    [StringLength(20, ErrorMessage = "O NIF não pode ter mais de {1} caracteres.")]
    public string NIF { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "A morada não pode ter mais de {1} caracteres.")]
    public string? Morada { get; set; }

    [StringLength(100, ErrorMessage = "A localidade não pode ter mais de {1} caracteres.")]
    public string? Localidade { get; set; }

    [Required(ErrorMessage = "Indique o email.")]
    [EmailAddress(ErrorMessage = "Email inválido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Indique a palavra-passe.")]
    [MinLength(6, ErrorMessage = "A palavra-passe deve ter pelo menos 6 caracteres.")]
    public string Password { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public bool Sucesso { get; set; }
    public string? Mensagem { get; set; }
    public string? Token { get; set; }
    public string? Email { get; set; }
    public string? Nome { get; set; }
    public List<string> Roles { get; set; } = new();
}

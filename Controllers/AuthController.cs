// Controllers/AuthController.cs

using Merma_API.Data;
using Merma_API.Models;
using Merma_API.Models.DTOs;
using Merma_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Merma_API.Controllers;

[ApiController]
[Route("[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _config;
    private readonly EmailService _emailService;

    public AuthController(AppDbContext context, IConfiguration config, EmailService emailService)
    {
        _context = context;
        _config = config;
        _emailService = emailService;
    }

    [HttpGet("ping")]
    public IActionResult Ping()
    {
        return Ok("API está funcionando ✅");
    }
    //"smtp.gmail.com", 587,
    public class TestSmtpRequest
    {
        public string Host { get; set; } = string.Empty;

        public int Port { get; set; }

        public string Mail { get; set; } = string.Empty;
    }

    [HttpPost("test-smtp")]
    public async Task<IActionResult> TestSmtp([FromBody] TestSmtpRequest request)
    {
        try
        {
            var client = new SmtpClient(request.Host, request.Port)
            {
                Credentials = new NetworkCredential("jortiz@epa.com.pa", "System32."),
                EnableSsl = true
            };

            var mail = new MailMessage
            {
                From = new MailAddress("jortiz@epa.com.pa"),
                Subject = "Test",
                Body = "Correo de prueba"
            };

            mail.To.Add(request.Mail);

            await client.SendMailAsync(mail);

            return Ok("EMAIL ENVIADO");
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    public class HashRequest
    {
        public string Password { get; set; } = string.Empty;
    }

    [Authorize]
    [HttpPost("hash")]
    public IActionResult Hash([FromBody] HashRequest request)
    {
        var hash = BCrypt.Net.BCrypt.HashPassword(request.Password);
        return Ok(new { hash });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            var response = new ApiResponse<List<UserLoginDto>>
            {
                Status = "FAIL",
                Data = new List<UserLoginDto>(),
                Message = string.Empty,
                Error = null
            };

            // Buscar el usuario
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Usuario == request.Usuario);

            if (user == null)
            {
                response.Message = "Usuario o contraseña incorrectos";
                return Unauthorized(response);
            }

            // Verificar contraseña
            bool isValid = BCrypt.Net.BCrypt.Verify(request.Password, user.pass);

            if (!isValid)
            {
                response.Message = "Usuario o contraseña incorrectos";
                return Unauthorized(response);
            }

            // Lógica JWT
            var tokenHandler = new JwtSecurityTokenHandler();

            var keyString = _config["Jwt:Key"];

            if (string.IsNullOrEmpty(keyString))
                throw new Exception("JWT Key no está configurada");

            var key = Encoding.UTF8.GetBytes(keyString);

            var timeExpireString = _config["Jwt:ExpiresInMinutes"];

            if (string.IsNullOrEmpty(timeExpireString))
                throw new Exception("Expires no está configurada");

            int timeExpire = int.Parse(timeExpireString);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim("usuario", user.Usuario),
                    new Claim(ClaimTypes.Name, $"{user.Usuario} {user.Ruta}")
                }),
                Expires = DateTime.UtcNow.AddMinutes(timeExpire),
                Issuer = _config["Jwt:Issuer"],
                Audience = _config["Jwt:Audience"],
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            var tokenString = tokenHandler.WriteToken(token);

            response.Status = "OK";
            response.Data.Add(new UserLoginDto
            {
                Id = user.Id,
                Usuario = user.Usuario,
                Ruta = user.Ruta,
                estado = user.estado,
                rol = user.rol,
                Nombre = user.Nombre,
                Token = tokenString
            });
            response.Message = "Inicio de sesión exitoso";
            response.Error = null;

            return Ok(response);
        }
        catch (Exception ex)
        {
            var errorResponse = new ApiResponse<List<UserLoginDto>>
            {
                Status = "FAIL",
                Data = new List<UserLoginDto>(),
                Message = "No se pudo iniciar sesión",
                Error = ex.Message
            };

            return BadRequest(errorResponse);
        }
    }

    public class ForgotPasswordRequest
    {
        public string Email { get; set; } = string.Empty;
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        try
        {
            var response = new ApiResponse<List<object>>
            {
                Status = "OK",
                Data = new List<object>(),
                Message = string.Empty,
                Error = null
            };

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Usuario == request.Email || u.Email == request.Email);

            if (user == null)
            {
                response.Message = "Si el usuario existe, se enviará un correo";
                return Ok(response);
            }


            var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

            user.ResetPasswordToken = token;
            user.ResetPasswordExpires = DateTime.UtcNow.AddHours(1);

            await _context.SaveChangesAsync();

            var hostFront = _config["Email:HostFront"];
            var resetLink = $"{hostFront}/reset-password?token={token}";

            var signature = @"
                <br/><br/>
                <table>
                    <tr>
                        <td style='padding-right:20px; border-right:2px solid #ccc;'>
                            <img src='cid:logo' width='300' />
                        </td>
                        <td style='padding-left: 8px;'>
                            <b style='font-family: Arial; font-size: 16px; margin-bottom: 5px;'>MermasAPP</b><br/>
                            <span style='font-family: Calibri; font-size: 14px; margin-bottom: 5px;'>Sistema de Mermas</span><br/><br/>
                            
                            📧 <a style='font-family: Arial; font-size: 12px; margin-bottom: 5px;' href='mailto:mermasapp@epa.com.pa'>mermasapp@epa.com.pa</a><br/>
                            🌐 <a style='font-family: Arial; font-size: 12px; margin-bottom: 5px;' href='https://www.epa.com.pa'>www.epa.com.pa</a>
                        </td>
                    </tr>
                </table>
                ";

            await _emailService.SendEmail(
                user.Email,
                "Recuperación de contraseña",
                $"<span>Recibimos una solicitud para restablecer tu contraseña de <b>MermasAPP</b>. Haz clic en el siguiente enlace para continuar:</span><br/><br/>" +
                $"<a href='{resetLink}'>Restablecer contraseña</a>" + signature
            );

            response.Message = "Si el usuario existe, se enviará un correo";
            return Ok(response);
        }
        catch (Exception ex)
        {

            var errorResponse = new ApiResponse<List<object>>
            {
                Status = "FAIL",
                Data = new List<object>(),
                Message = "No se pudo restablecer la contraseña",
                Error = ex.Message
            };

            return BadRequest(errorResponse);
        }
    }

    public class ResetPasswordRequest
    {
        public string Email { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
        public string ResetPasswordToken { get; set; } = string.Empty;
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        try
        {
            var response = new ApiResponse<List<object>>
            {
                Status = "OK",
                Data = new List<object>(),
                Message = string.Empty,
                Error = null
            };

            var user = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.Email == request.Email &&
                    u.ResetPasswordToken == request.ResetPasswordToken);

            // Token inválido
            if (user == null)
            {
                response.Status = "FAIL";
                response.Message = "Token inválido";
                response.Error = "INVALID_TOKEN";

                return BadRequest(response);
            }

            // Token expirado
            if (!user.ResetPasswordExpires.HasValue ||
                user.ResetPasswordExpires < DateTime.UtcNow)
            {
                response.Status = "FAIL";
                response.Message = "El token ha expirado";
                response.Error = "TOKEN_EXPIRED";

                return BadRequest(response);
            }

            // Actualizar contraseña
            user.pass = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

            // Limpiar token
            user.ResetPasswordToken = null;
            user.ResetPasswordExpires = null;

            await _context.SaveChangesAsync();

            response.Message = "Contraseña restablecida con éxito";

            return Ok(response);
        }
        catch (Exception ex)
        {

            var errorResponse = new ApiResponse<List<object>>
            {
                Status = "FAIL",
                Data = new List<object>(),
                Message = "No se pudo restablecer la contraseña",
                Error = ex.Message
            };

            return BadRequest(errorResponse);
        }
    }
}
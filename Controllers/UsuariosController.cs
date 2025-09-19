using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhaApiLivros.Data;
using MinhaApiLivros.Models;
using System.Security.Claims;

namespace MinhaApiLivros.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsuariosController : ControllerBase
    {
        // Injetando dependências
        private readonly ApiDbContext _context;
        private readonly IConfiguration _configuration;

        public UsuariosController(ApiDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // Cadastro de usuário, POST no endpoint "/api/Usuarios/register" a partir das informações passadas na requisição e formatadas na entidade Usuario.cs
        [HttpPost("register")]
        public IActionResult Register(Usuario usuario)
        {
            // Valida se o email passado pra novo registro já foi cadastrado
            if (_context.Usuarios.Any(u => u.Email == usuario.Email))
                return BadRequest("Usuário já cadastrado com esse email.");
            // Se passar, salva no db e retorna com um status OK (200)
            _context.Usuarios.Add(usuario);
            _context.SaveChanges();

            //Cria um "objeto de retorno" para retornar sem os dados criados sem senha
             var usuarioAtualizado = new
            {
                usuario.Id,
                usuario.Nome,
                usuario.RU,
                usuario.Curso,
                usuario.Email
            };

            return Ok(usuarioAtualizado);
            // Essa é a forma de criar os usuários, já que esta api é desenhada para só ter acesso de manipulação de livros quem tem login
        }

        // Login de usuário
        [HttpPost("login")]
        public IActionResult Login(LoginRequest request)
        {
            //Verifica se o email e a senha passados bate com os do banco
           var usuario = _context.Usuarios.FirstOrDefault(u => u.Email == request.Email && u.Senha == request.Senha);
            if (usuario == null)
                return Unauthorized("Email ou senha inválidos.");

            // Se a verificação anterior passar, pega a chave JWT configurada na class Program e verifica se não é nula
            var jwtKey = _configuration["JwtKey"];
            if (string.IsNullOrEmpty(jwtKey))
                throw new Exception("JwtKey não foi configurada no Program.cs!");

            var key = System.Text.Encoding.ASCII.GetBytes(jwtKey);

            // Cria manipulador token JWT
            var tokenHandler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
            //Define informações do token que será gerado
            var tokenDescriptor = new Microsoft.IdentityModel.Tokens.SecurityTokenDescriptor
            {
                //Define a identidade do usuario, quais claims (infos) vão dentro do token
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                    new Claim(ClaimTypes.Name, usuario.Nome ?? String.Empty),
                    new Claim(ClaimTypes.Email, usuario.Email ?? String.Empty)
                }),
                Expires = DateTime.UtcNow.AddHours(2), //Temmpo de expiração do token
                SigningCredentials = new Microsoft.IdentityModel.Tokens.SigningCredentials(
                    new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(key),
                    Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256Signature
                ) //Acima é definido as credenciais de assinatura do token, chave secreta + alg de criptografia
            };

            // Cria token com base no que definiu-se acima
            var token = tokenHandler.CreateToken(tokenDescriptor);
            var tokenString = tokenHandler.WriteToken(token); //Converte para string

            return Ok(new { Token = tokenString }); //Retorna 200 com o token em json como resposta

        }

        // -------------------- ENDPOINTS --------------------

        // Método GET, que busca todos os usuários no endpoint 'api/usuarios'
        [Authorize] // Garante que apenas usuários autenticados com token válido podem acessar
        [HttpGet]
        public IActionResult GetUsuarios() // Assinatura do método
        {
            // Verifica se o token realmente contém o Claim de identificação do usuário
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdString == null)
                return Unauthorized("Token inválido ou expirado"); // Retorna 401 se não houver claim válido

            // Converte o ID do token para inteiro (pode ser usado para lógica futura ou permissões)
            var userId = int.Parse(userIdString);

            // Busca todos os usuários no banco de dados
            var usuarios = _context.Usuarios.ToList();

            // Se não houver usuários, retorna 404 (NotFound)
            if (!usuarios.Any())
                return NotFound("Nenhum usuário encontrado.");

            // Prepara lista de retorno de objetos sem expor a senha
            var usuariosSemSenha = usuarios.Select(u => new 
            {
                u.Id,
                u.Nome,
                u.RU,
                u.Curso,
                u.Email
            }).ToList();

            // Retorna 200 OK com a lista de usuários, sem incluir senha
            return Ok(usuariosSemSenha);
        }


        // Método PUT, atualiza dados do usuário no endpoint "api/usuarios/{id}"
        [Authorize] // Garante que apenas usuários autenticados com token válido podem acessar
        [HttpPut("{id}")]
        public IActionResult UpdateUsuario(int id, Usuario updatedUser)
        {
            // Pega o ID do usuário a partir do token JWT
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdString == null)
                return Unauthorized("Token inválido ou expirado"); // Retorna 401 se o token não estiver presente ou inválido

            // Converte o ID do token para inteiro (pode ser usado para verificar permissão)
            var userIdToken = int.Parse(userIdString);

            // Busca o usuário no banco pelo ID passado na rota
            var usuario = _context.Usuarios.Find(id);
            if (usuario == null)
                return NotFound("Usuário não encontrado."); // Retorna 404 se não existir

            // Atualiza os dados com as informações recebidas na requisição
            usuario.Nome = updatedUser.Nome;
            usuario.RU = updatedUser.RU;
            usuario.Curso = updatedUser.Curso;
            usuario.Email = updatedUser.Email;

            // Atualiza a senha somente se o campo for enviado
            if (!string.IsNullOrEmpty(updatedUser.Senha))
                usuario.Senha = updatedUser.Senha;

            // Salva as alterações no banco de dados
            _context.SaveChanges();

            // Prepara o objeto de retorno sem a senha, por segurança
            var usuarioAtualizado = new
            {
                usuario.Id,
                usuario.Nome,
                usuario.RU,
                usuario.Curso,
                usuario.Email
            };

            // Retorna 200 OK com os dados atualizados, sem expor a senha
            return Ok(usuarioAtualizado);
        }


        // Método DELETE, deleta usuário por id passado, no endpoint "api/usuarios/{id}"
        [Authorize]
        [HttpDelete("{id}")]
        public IActionResult DeleteUsuario(int id)
        {
            //Procura no db por id pego na uri da req
            var usuario = _context.Usuarios.Find(id);
            if (usuario == null) return NotFound();

            //Se houver, deleta e salva a alteração
            _context.Usuarios.Remove(usuario);
            _context.SaveChanges();
            //Retorna status 204
            return NoContent();
        }

    }
}

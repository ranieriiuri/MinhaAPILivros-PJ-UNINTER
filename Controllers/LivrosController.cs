using Microsoft.AspNetCore.Mvc;
using MinhaApiLivros.Data;
using MinhaApiLivros.Models;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Authorization;

namespace MinhaApiLivros.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class LivrosController : ControllerBase
    {
        // Injeta o db context
        private readonly ApiDbContext _context;

        public LivrosController(ApiDbContext context)
        {
            _context = context;

            //Popula dados iniciais no db com os 3 livros requisitados no exercício, se estiver vazio
            if (!_context.Livros.Any())
            {
                _context.Livros.AddRange(new List<Livro>
                {
                    new Livro { Titulo="Programação Back End II", Autor="Cleverson Lopes LEDUR", Ano="2019", Editora="SAGAH"},
                    new Livro { Titulo="Programação Back End III", Autor="Pedro H. Chagas FREITAS [et al.]", Ano="2021", Editora="SAGAH"},
                    new Livro { Titulo="Ajax, RICH Internet Applications e desenvolvimento Web", Autor="Paul J. DEITEL", Ano="2008", Editora="Pearson Prentice Hall"}
                });
                _context.SaveChanges();
            }
        }

        // Endpoint que busca livros com GET no endpoint "/api/Livros"
        [HttpGet]
        public IActionResult GetLivros()
        {
            return Ok(_context.Livros.ToList()); // Retorna status 200 e uma lista com os mesmos
        }

        // Cria livro no db, utilizando POST no endpoint "/api/Livros"
        [HttpPost]
        public IActionResult AddLivro(Livro livro) //Recebe as informações na req e capta com a entidade Livro.cs
        {
            //Adic o livro no db, salva as mudanças no db (em memória)
            _context.Livros.Add(livro);
            _context.SaveChanges();
            // Retorna 201(created), gera automaticamente a url para acessar o livro, chama a "GetLivros para passar o id do novo livro
            return CreatedAtAction(nameof(GetLivros), new { id = livro.Id }, livro);
        }

        //Atualiza livro por id    
        [HttpPut("{id}")]
        public IActionResult UpdateLivro(int id, Livro livro)
        {
            //Verifica se existe algum livro com esse id
            var livroDb = _context.Livros.Find(id);
            if (livroDb == null) return NotFound();

            //Se tiver, atualiza com as informações passadas na req
            livroDb.Titulo = livro.Titulo;
            livroDb.Autor = livro.Autor;
            livroDb.Ano = livro.Ano;
            livroDb.Editora = livro.Editora;

            // Salva no db e retorna status 204
            _context.SaveChanges();
            return NoContent();
        }

        //Apaga livro por id
        [HttpDelete("{id}")]
        public IActionResult DeleteLivro(int id)
        {
            //Valida se existe no db
            var livroDb = _context.Livros.Find(id);
            if (livroDb == null) return NotFound();

            //Se houver, remove, salva a alteração e retorna status 204
            _context.Livros.Remove(livroDb);
            _context.SaveChanges();
            return NoContent();
        }
    }
}

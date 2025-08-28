using MathNet.Numerics;
using MathNet.Numerics.Distributions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing.Constraints;
using Npgsql;
using ScottPlot.Colormaps;

namespace ApiDatos.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class InteresController : ControllerBase
    {
        private readonly string connection;

        public InteresController(IConfiguration configuration)
        {
            connection = configuration.GetConnectionString("DefaultConnection");
        }
        //Nombres de cada tablas
        private static readonly HashSet<string> TablasValidas = new()
        {
            "pois","segmentos"
        };
        //Validador de las tablas
        private bool EsTablaValida(string tabla)
        {
            return TablasValidas.Contains(tabla.ToLower());
        }
        // Método que devuelve la lista de segmentos o POIs
        [HttpGet]
        async public Task<IActionResult> GetAll([FromQuery] string opcion)
        {
            string[] nombres;
            List<String> result = new List<String>();
            // Comprobamos que la tabla sea correcta
            if (!EsTablaValida(opcion)) { return BadRequest("Tabla no válida"); }
            // Abrimos la conexión con la BD
            using var conn = new NpgsqlConnection(connection);
            await conn.OpenAsync();

            // Consulta a ejecutar
            var sql = $@"SELECT nombre
                        FROM {opcion}";

            using var cmd = new NpgsqlCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();

            // Leemos y guardamos cada fila de la BD como una medida separada
            while (await reader.ReadAsync())
            {
                string nombre = reader.GetString(0);
                result.Add(nombre);
            }

            nombres = result.ToArray();
            return Ok(nombres);
        }
    }
}

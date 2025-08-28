using MathNet.Numerics;
using MathNet.Numerics.Distributions;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Npgsql;
using System.Text.Json;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace ApiDatos.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SegmentoController : ControllerBase
    {
        private readonly string connection;

        public SegmentoController(IConfiguration configuration)
        {
            connection = configuration.GetConnectionString("DefaultConnection");
        }
        //Nombres de cada tablas
        private static readonly HashSet<string> TablasValidas = new()
        {
            "nivson", "p25", "p10", "no2"
        };
        //Validador de las tablas
        private bool EsTablaValida(string tabla)
        {
            return TablasValidas.Contains(tabla.ToLower());
        }
        // Método para devolver los puntos del segmento elegido
        [HttpGet("{tabla}")]
        public async Task<IActionResult> GetSeg(string tabla, [FromQuery] string nombre, [FromQuery] DateTime inicio, [FromQuery] DateTime fin, [FromQuery] int minVa, [FromQuery] int maxVa, [FromQuery] int minVe, [FromQuery] int maxVe)
        {
            try
            {
                //Validamos la tabla
                if (!EsTablaValida(tabla)) { return BadRequest("Tabla no válida"); }
                // Array con las BBox
                double[][] listaBBox = Array.Empty<double[]>();
                // Abrimos la conexión
                using var conn = new NpgsqlConnection(connection);
                await conn.OpenAsync();
                // Consulta para obtener la lista
                var sql_lista = @"SELECT bounding_boxes FROM segmentos
                                  WHERE nombre = @nom";
                using (var cmd_lista = new NpgsqlCommand(sql_lista, conn))
                {
                    cmd_lista.Parameters.AddWithValue("nom", nombre);
                    using var reader_lista = await cmd_lista.ExecuteReaderAsync();
                    // Leemos las coordenadas del marcador
                    while (await reader_lista.ReadAsync())
                    {
                        if (!reader_lista.IsDBNull(0))
                        {
                            var doc = reader_lista.GetFieldValue<JsonDocument>(0);
                            listaBBox = doc.RootElement.Deserialize<double[][]>();
                        }
                    }
                }               
                // Lista para guardar los valores de la BD
                var features = new List<object>();
                for (int i = 0; i < listaBBox.Length; i++)
                {
                    // Consulta a ejecutar
                    var sql = $@"SELECT lat, lon, value, time, vel
                        FROM {tabla}
                        WHERE time >= @inicio AND time < @fin AND flag = 1 
                        AND lat >= @minLat AND lat <= @maxLat
                        AND lon >= @minLon AND lon <= @maxLon
                        AND vel >= @minVe AND vel < @maxVe
                        AND value >= @minVa AND value < @maxVa
                        ORDER BY route, time";
                    // Metemos las coordenadas como parametros
                    using var cmd = new NpgsqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("inicio", inicio.Date);
                    cmd.Parameters.AddWithValue("fin", fin.Date.AddDays(1));
                    cmd.Parameters.AddWithValue("minLat", listaBBox[i][1]);
                    cmd.Parameters.AddWithValue("maxLat", listaBBox[i][3]);
                    cmd.Parameters.AddWithValue("minLon", listaBBox[i][0]);
                    cmd.Parameters.AddWithValue("maxLon", listaBBox[i][2]);
                    cmd.Parameters.AddWithValue("minVe", minVe);
                    cmd.Parameters.AddWithValue("maxVe", maxVe);
                    cmd.Parameters.AddWithValue("minVa", minVa);
                    cmd.Parameters.AddWithValue("maxVa", maxVa);
                    using var reader = await cmd.ExecuteReaderAsync();
                    // Leemos todos los puntos y los metemos en la lista de Features
                    while (await reader.ReadAsync())
                    {
                        double lat = reader.GetDouble(0);
                        double lon = reader.GetDouble(1);
                        double valor = reader.GetDouble(2);
                        DateTime tiempo = reader.GetDateTime(3);
                        string dia = tiempo.ToString("dd/MM/yyyy");
                        string hora = tiempo.ToString("T");
                        int vel = reader.GetInt32(4);

                        // Punto
                        features.Add(new
                        {
                            type = "Feature",
                            geometry = new
                            {
                                type = "Point",
                                coordinates = new[] { lon, lat }
                            },
                            properties = new { valor, dia, hora, vel}
                        });
                    }
                }
                //Creamos la respuesta GeoJson con los puntos
                var geojson = new
                {
                    type = "FeatureCollection",
                    features = features
                };

                return Ok(geojson);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // Método para guardar un segmento
        [HttpPost]
        public async Task<IActionResult> PostSeg([FromBody] SegDto Seg)
        {
            try
            {
                if (Seg.nombre == null || Seg.nombre.Length == 0) { return BadRequest("Tabla no válida"); }
                using var conn = new NpgsqlConnection(connection);
                await conn.OpenAsync();

                var sql = "INSERT INTO segmentos (nombre, bounding_boxes) VALUES (@nombre, @boxes)";
                await using var cmd = new NpgsqlCommand(sql, conn);

                cmd.Parameters.AddWithValue("nombre", Seg.nombre);

                // Serializamos a JSON
                var jsonBoxes = JsonConvert.SerializeObject(Seg.listaBBox);
                cmd.Parameters.AddWithValue("boxes", NpgsqlTypes.NpgsqlDbType.Jsonb, jsonBoxes);

                var filasAfectadas = await cmd.ExecuteNonQueryAsync();

                return Ok(new
                {
                    message = "Segmento guardado exitosamente",
                    rows = filasAfectadas,
                    data = Seg
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
        [HttpDelete]
        public async Task<IActionResult> DeletePOI([FromQuery] string nombre)
        {
            try
            {
                // Abrimos la conexión
                await using var conn = new NpgsqlConnection(connection);
                await conn.OpenAsync();
                // Consulta a ejecutar
                var sql = @"DELETE FROM segmentos WHERE nombre = @nom";
                // Añadimos los parametros
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("nom", nombre);
                // Ejecutamos
                var filasAfectadas = await cmd.ExecuteNonQueryAsync();
                // Respuesta de que la inserción fue correcta
                return Ok(new
                {
                    message = "Segmento borrado exitosamente",
                    rows = filasAfectadas
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("{tabla}/Max")]
        public async Task<IActionResult> GetMax(string tabla, [FromQuery] string nombre, [FromQuery] DateTime inicio, [FromQuery] DateTime fin, [FromQuery] int minVa, [FromQuery] int maxVa, [FromQuery] int minVe, [FromQuery] int maxVe)
        {
            //Validamos la tabla
            if (!EsTablaValida(tabla)) { return BadRequest("Tabla no válida"); }

            var Max = new Medida();
            var Min = new Medida();

            Max.valor = 0;
            Min.valor = 1000;

            // Array con las BBox
            double[][] listaBBox = Array.Empty<double[]>();

            using var conn = new NpgsqlConnection(connection);
            await conn.OpenAsync();

            // Consulta para obtener la lista
            var sql_lista = @"SELECT bounding_boxes FROM segmentos
                                  WHERE nombre = @nom";
            using (var cmd_lista = new NpgsqlCommand(sql_lista, conn))
            {
                cmd_lista.Parameters.AddWithValue("nom", nombre);
                using var reader_lista = await cmd_lista.ExecuteReaderAsync();
                // Leemos las coordenadas del marcador
                while (await reader_lista.ReadAsync())
                {
                    if (!reader_lista.IsDBNull(0))
                    {
                        var doc = reader_lista.GetFieldValue<JsonDocument>(0);
                        listaBBox = doc.RootElement.Deserialize<double[][]>();
                    }
                }
            }

            // Lista para guardar los valores de la BD
            var features = new List<object>();
            for (int i = 0; i < listaBBox.Length; i++)
            {
                // === PRIMER COMANDO: MAX ===
                var sql_Max = $@"
                SELECT value, time, vel FROM {tabla}
                WHERE time BETWEEN @inicio AND @fin
                AND value = (
                SELECT MAX(value) FROM {tabla}
                WHERE time BETWEEN @inicio AND @fin
                AND lat >= @minLat AND lat <= @maxLat
                AND lon >= @minLon AND lon <= @maxLon
                AND vel >= @minVe AND vel < @maxVe
                AND value >= @minVa AND value < @maxVa
                )";

                using (var cmd = new NpgsqlCommand(sql_Max, conn))
                {
                    cmd.Parameters.AddWithValue("inicio", inicio.Date);
                    cmd.Parameters.AddWithValue("fin", fin.Date.AddDays(1));
                    cmd.Parameters.AddWithValue("minLat", listaBBox[i][1]);
                    cmd.Parameters.AddWithValue("maxLat", listaBBox[i][3]);
                    cmd.Parameters.AddWithValue("minLon", listaBBox[i][0]);
                    cmd.Parameters.AddWithValue("maxLon", listaBBox[i][2]);
                    cmd.Parameters.AddWithValue("minVe", minVe);
                    cmd.Parameters.AddWithValue("maxVe", maxVe);
                    cmd.Parameters.AddWithValue("minVa", minVa);
                    cmd.Parameters.AddWithValue("maxVa", maxVa);

                    using var reader = await cmd.ExecuteReaderAsync();
                    if (await reader.ReadAsync())
                    {
                        // Comprobamos que el máximo en este bounding box es mayor al último max encontrado
                        double valor = reader.GetDouble(0);
                        if (Max.valor <= valor)
                        {
                            // Leemos el máximo y guardamos el dia con la hora
                            Max.valor = valor;
                            DateTime tiempo = reader.GetDateTime(1);
                            Max.Dia = tiempo.ToString("dd/MM/yyyy");
                            Max.Hora = tiempo.ToString("T");
                            Max.Vel = reader.GetInt32(2);
                        }                       
                    }
                }

                // === SEGUNDO COMANDO: MIN ===
                var sql_Min = $@"
                SELECT value, time, vel FROM {tabla}
                WHERE time BETWEEN @inicio AND @fin
                AND value = (
                SELECT MIN(value) FROM {tabla}
                WHERE time BETWEEN @inicio AND @fin
                AND lat >= @minLat AND lat <= @maxLat
                AND lon >= @minLon AND lon <= @maxLon
                AND vel >= @minVe AND vel < @maxVe
                AND value >= @minVa AND value < @maxVa
                )";

                using (var cmd_Min = new NpgsqlCommand(sql_Min, conn))
                {
                    cmd_Min.Parameters.AddWithValue("inicio", inicio.Date);
                    cmd_Min.Parameters.AddWithValue("fin", fin.Date.AddDays(1));
                    cmd_Min.Parameters.AddWithValue("minLat", listaBBox[i][1]);
                    cmd_Min.Parameters.AddWithValue("maxLat", listaBBox[i][3]);
                    cmd_Min.Parameters.AddWithValue("minLon", listaBBox[i][0]);
                    cmd_Min.Parameters.AddWithValue("maxLon", listaBBox[i][2]);
                    cmd_Min.Parameters.AddWithValue("minVe", minVe);
                    cmd_Min.Parameters.AddWithValue("maxVe", maxVe);
                    cmd_Min.Parameters.AddWithValue("minVa", minVa);
                    cmd_Min.Parameters.AddWithValue("maxVa", maxVa);

                    using var readerMin = await cmd_Min.ExecuteReaderAsync();
                    if (await readerMin.ReadAsync())
                    {
                        // Comprobamos que el máximo en este bounding box es mayor al último max encontrado
                        double valor = readerMin.GetDouble(0);
                        if (Min.valor >= valor)
                        {
                            // Leemos el minimo y guardamos el dia con la hora
                            Min.valor = valor;
                            DateTime tiempo = readerMin.GetDateTime(1);
                            Min.Dia = tiempo.ToString("dd/MM/yyyy");
                            Min.Hora = tiempo.ToString("T");
                            Min.Vel = readerMin.GetInt32(2);
                        }
                            
                    }
                }
            }
            // Mandamos el max y min como respuesta
            return Ok(new { Max, Min });
        }
    }
}

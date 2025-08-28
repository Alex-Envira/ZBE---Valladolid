using Microsoft.AspNetCore.Mvc;
using Npgsql;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace ApiDatos.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PoiController : ControllerBase
    {
        private readonly string connection;

        public PoiController(IConfiguration configuration)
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
        // Método para guardar un POI
        [HttpPost]
        public async Task<IActionResult> PostPOI([FromBody] PoiDto poi)
        {
            try
            {
                if(poi.Nombre == null || poi.Nombre.Length == 0) { return BadRequest("Tabla no válida"); }
                // Abrimos la conexión
                await using var conn = new NpgsqlConnection(connection);
                await conn.OpenAsync();
                // Consulta a ejecutar
                var sql = @"INSERT INTO pois (nombre, lat, lon)
                    VALUES (@nom, @lat, @lon)";
                // Añadimos los parametros
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("nom", poi.Nombre);
                cmd.Parameters.AddWithValue("lat", poi.Lat);
                cmd.Parameters.AddWithValue("lon", poi.Lon);
                // Ejecutamos
                var filasAfectadas = await cmd.ExecuteNonQueryAsync();
                // Respuesta de que la inserción fue correcta
                return Ok(new
                {
                    message = "POI guardado exitosamente",
                    rows = filasAfectadas,
                    data = poi
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
        // Método para devolver los puntos del POI elegido
        [HttpGet("{tabla}")]
        public async Task<IActionResult> GetPOI(string tabla, [FromQuery] string nombre, [FromQuery] DateTime inicio, [FromQuery] DateTime fin, [FromQuery] int minVa, [FromQuery] int maxVa, [FromQuery] int minVe, [FromQuery] int maxVe)
        {
            //Validamos la tabla
            if (!EsTablaValida(tabla)) { return BadRequest("Tabla no válida"); }
            // Variables para las coordenadas
            double lati = 0;
            double lng = 0;
            // Conexión a la base de datos
            using var conn = new NpgsqlConnection(connection);
            await conn.OpenAsync();
            // Consulta para las coords
            var sql_coords = @"Select lat, lon
                                FROM pois
                                WHERE nombre = @nom";
            using (var cmd_coords = new NpgsqlCommand(sql_coords, conn))
            {
                cmd_coords.Parameters.AddWithValue("nom", nombre);
                using var reader_coords = await cmd_coords.ExecuteReaderAsync();
                // Leemos las coordenadas del marcador
                while (await reader_coords.ReadAsync())
                {
                    lati = reader_coords.GetDouble(0);
                    lng = reader_coords.GetDouble(1);
                }
            }                        
            // Lista para guardar los valores de la BD
            var features = new List<Object>();
            // Consulta a realizar
            var sql = $@"SELECT lat, lon, value, time, vel
                        FROM {tabla}
                        WHERE 6371000 * acos(
                        cos(radians(@lat)) * cos(radians(lat)) *
                        cos(radians(lon) - radians(@lng)) +
                        sin(radians(@lat)) * sin(radians(lat))
                        ) < 20 
                        AND time >= @inicio AND time < @fin AND flag = 1 
                        AND vel >= @minVe AND vel < @maxVe
                        AND value >= @minVa AND value < @maxVa;";
            // Metemos las coordenadas como parametros
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("lat", lati);
            cmd.Parameters.AddWithValue("lng", lng);
            cmd.Parameters.AddWithValue("inicio", inicio.Date);
            cmd.Parameters.AddWithValue("fin", fin.Date.AddDays(1));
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
            //Creamos la respuesta GeoJson con los puntos
            var geojson = new
            {
                type = "FeatureCollection",
                features = features
            };

            return Ok(geojson);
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
                var sql = @"DELETE FROM pois WHERE nombre = @nom";
                // Añadimos los parametros
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("nom", nombre);
                // Ejecutamos
                var filasAfectadas = await cmd.ExecuteNonQueryAsync();
                // Respuesta de que la inserción fue correcta
                return Ok(new
                {
                    message = "POI borrado exitosamente",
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

            // Variables para las coordenadas
            double lati = 0;
            double lng = 0;

            using var conn = new NpgsqlConnection(connection);
            await conn.OpenAsync();

            // Consulta para las coords
            var sql_coords = @"Select lat, lon
                                FROM pois
                                WHERE nombre = @nom";
            using (var cmd_coords = new NpgsqlCommand(sql_coords, conn))
            {
                cmd_coords.Parameters.AddWithValue("nom", nombre);
                using var reader_coords = await cmd_coords.ExecuteReaderAsync();
                // Leemos las coordenadas del marcador
                while (await reader_coords.ReadAsync())
                {
                    lati = reader_coords.GetDouble(0);
                    lng = reader_coords.GetDouble(1);
                }
            }

            // === PRIMER COMANDO: MAX ===
            var sql_Max = $@"
            SELECT value, time, vel FROM {tabla}
            WHERE time BETWEEN @inicio AND @fin
            AND value = (
            SELECT MAX(value) FROM {tabla}
            WHERE 6371000 * acos(
            cos(radians(@lat)) * cos(radians(lat)) *
            cos(radians(lon) - radians(@lng)) +
            sin(radians(@lat)) * sin(radians(lat))
            ) < 20 
            AND time >= @inicio AND time < @fin AND flag = 1 
            AND vel >= @minVe AND vel < @maxVe
            AND value >= @minVa AND value < @maxVa)";

            using (var cmd = new NpgsqlCommand(sql_Max, conn))
            {
                cmd.Parameters.AddWithValue("inicio", inicio.Date);
                cmd.Parameters.AddWithValue("fin", fin.Date.AddDays(1));
                cmd.Parameters.AddWithValue("lat", lati);
                cmd.Parameters.AddWithValue("lng", lng);
                cmd.Parameters.AddWithValue("minVe", minVe);
                cmd.Parameters.AddWithValue("maxVe", maxVe);
                cmd.Parameters.AddWithValue("minVa", minVa);
                cmd.Parameters.AddWithValue("maxVa", maxVa);

                using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    // Leemos el máximo y guardamos el dia con la hora
                    Max.valor = reader.GetDouble(0);
                    DateTime tiempo = reader.GetDateTime(1);
                    Max.Dia = tiempo.ToString("dd/MM/yyyy");
                    Max.Hora = tiempo.ToString("T");
                    Max.Vel = reader.GetInt32(2);
                }
            }

            // === SEGUNDO COMANDO: MIN ===
            var sql_Min = $@"
            SELECT value, time, vel FROM {tabla}
            WHERE time BETWEEN @inicio AND @fin
            AND value = (
            SELECT MIN(value) FROM {tabla}
            WHERE 6371000 * acos(
            cos(radians(@lat)) * cos(radians(lat)) *
            cos(radians(lon) - radians(@lng)) +
            sin(radians(@lat)) * sin(radians(lat))
            ) < 20 
            AND time >= @inicio AND time < @fin AND flag = 1 
            AND vel >= @minVe AND vel < @maxVe
            AND value >= @minVa AND value < @maxVa)";

            using (var cmd_Min = new NpgsqlCommand(sql_Min, conn))
            {
                cmd_Min.Parameters.AddWithValue("inicio", inicio.Date);
                cmd_Min.Parameters.AddWithValue("fin", fin.Date.AddDays(1));
                cmd_Min.Parameters.AddWithValue("lat", lati);
                cmd_Min.Parameters.AddWithValue("lng", lng);
                cmd_Min.Parameters.AddWithValue("minVe", minVe);
                cmd_Min.Parameters.AddWithValue("maxVe", maxVe);
                cmd_Min.Parameters.AddWithValue("minVa", minVa);
                cmd_Min.Parameters.AddWithValue("maxVa", maxVa);

                using var readerMin = await cmd_Min.ExecuteReaderAsync();
                if (await readerMin.ReadAsync())
                {
                    // Leemos el minimo y guardamos el dia con la hora
                    Min.valor = readerMin.GetDouble(0);
                    DateTime tiempo = readerMin.GetDateTime(1);
                    Min.Dia = tiempo.ToString("dd/MM/yyyy");
                    Min.Hora = tiempo.ToString("T");
                    Min.Vel = readerMin.GetInt32(2);
                }
            }
            // Mandamos el max y min como respuesta
            return Ok(new { Max, Min });
        }
    }
}

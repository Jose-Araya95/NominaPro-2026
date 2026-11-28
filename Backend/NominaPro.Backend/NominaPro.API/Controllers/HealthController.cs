using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;

namespace NominaPro.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HealthController : ControllerBase
    {
        private readonly IMongoDatabase _database;

        public HealthController(IMongoDatabase database)
        {
            _database = database;
        }

        [HttpGet]
        public async Task<IActionResult> CheckDatabaseConnection()
        {
            try
            {
                await _database.RunCommandAsync((Command<BsonDocument>)"{ping:1}");
                return Ok(new
                {
                    estado = "OK",
                    mensaje = "Conectado exitosamente a MongoDB Atlas",
                    baseDeDatos = _database.DatabaseNamespace.DatabaseName
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    estado = "Error",
                    mensaje = "No se pudo conectar a MongoDB Atlas",
                    detalle = ex.Message
                });
            }
        }
    }
}
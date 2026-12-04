using MongoDB.Bson;
using MongoDB.Driver;
using NominaPro.API.Entities;

namespace NominaPro.API.Services
{
    public class DataSeederService
    {
        private readonly IMongoDatabase _database;

        private readonly IConfiguration _config;

        public DataSeederService(IMongoDatabase database, IConfiguration config)
        {
            _database = database;
            _config = config;
        }

        public async Task SeedAsync()
        {
            // 1. Usuario Admin y Departamento base
            var usuariosCol = _database.GetCollection<Usuario>("usuarios");
            if (await usuariosCol.CountDocumentsAsync(_ => true) == 0)
            {
                var claveInicial = _config["Bootstrap:AdminPassword"];
                if (string.IsNullOrWhiteSpace(claveInicial) || claveInicial.Length < 12)
                    throw new InvalidOperationException("Configure Bootstrap:AdminPassword en el entorno privado para inicializar los usuarios.");

                var departamentosCol = _database.GetCollection<Departamento>("departamentos");
                var empleadosCol = _database.GetCollection<Empleado>("empleados");

                var deptoRRHH = new Departamento
                {
                    Nombre = "Recursos Humanos y Nómina",
                    Descripcion = "Departamento encargado de la gestión del talento humano y planillas."
                };
                await departamentosCol.InsertOneAsync(deptoRRHH);

                var empleadoAdmin = new Empleado
                {
                    Identificacion = "1-0000-0000",
                    Nombre = "Administrador RR.HH.",
                    DepartamentoId = deptoRRHH.Id!,
                    Puesto = "Director de Recursos Humanos",
                    JefaturaId = null,
                    FechaIngreso = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    SalarioBase = 1500000m,
                    TipoJornada = "Tiempo Completo",
                    Horario = new HorarioEmpleado(),
                    Activo = true
                };
                await empleadosCol.InsertOneAsync(empleadoAdmin);

                await usuariosCol.InsertOneAsync(new Usuario
                {
                    EmpleadoId = empleadoAdmin.Id,
                    Correo = "admin@nominapro.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(claveInicial),
                    Rol = "RRHHNomina"
                });
            }

            // 2. Tipos de Permiso
            var tiposPermisoCol = _database.GetCollection<TipoPermiso>("tiposPermiso");
            if (await tiposPermisoCol.CountDocumentsAsync(_ => true) == 0)
            {
                await tiposPermisoCol.InsertManyAsync(new[]
                {
                    new TipoPermiso { Nombre = "Cita Médica", Descripcion = "Asistencia a consulta médica personal o de dependientes." },
                    new TipoPermiso { Nombre = "Asuntos Personales", Descripcion = "Trámites personales urgentes." },
                    new TipoPermiso { Nombre = "Licencia por Duelo", Descripcion = "Fallecimiento de familiar directo." },
                    new TipoPermiso { Nombre = "Estudio / Examen", Descripcion = "Permiso académico universitario." }
                });
            }

            // 3. Tipos de Hora Extra
            var tiposHoraExtraCol = _database.GetCollection<TipoHoraExtra>("tiposHoraExtra");
            if (await tiposHoraExtraCol.CountDocumentsAsync(_ => true) == 0)
            {
                await tiposHoraExtraCol.InsertManyAsync(new[]
                {
                    new TipoHoraExtra { Nombre = "Diurna", Recargo = 1.5m },
                    new TipoHoraExtra { Nombre = "Nocturna", Recargo = 1.5m },
                    new TipoHoraExtra { Nombre = "Feriado", Recargo = 2.0m }
                });
            }

            // 4. Motivos de Liquidación (los 5 exactos del enunciado)
            var motivosCol = _database.GetCollection<MotivoLiquidacion>("motivosLiquidacion");
            if (await motivosCol.CountDocumentsAsync(_ => true) == 0)
            {
                await motivosCol.InsertManyAsync(new[]
                {
                    new MotivoLiquidacion { Nombre = "Renuncia", Descripcion = "Terminación voluntaria por parte del colaborador." },
                    new MotivoLiquidacion { Nombre = "Despido con responsabilidad patronal", Descripcion = "Terminación por el patrono con pago de preaviso y cesantía." },
                    new MotivoLiquidacion { Nombre = "Despido sin responsabilidad patronal", Descripcion = "Terminación por falta grave comprobada." },
                    new MotivoLiquidacion { Nombre = "Mutuo acuerdo", Descripcion = "Terminación pactada entre ambas partes." },
                    new MotivoLiquidacion { Nombre = "Fin de contrato", Descripcion = "Vencimiento del plazo pactado." }
                });
            }

            // 5. Parámetros de Ley (configurables desde UI/API sin hardcodear en cálculos)
            var parametrosCol = _database.GetCollection<ParametroLey>("parametrosLey");
            if (await parametrosCol.CountDocumentsAsync(_ => true) == 0)
            {
                await parametrosCol.InsertManyAsync(new[]
                {
                    new ParametroLey { Tipo = "CargaSocial", Nombre = "CCSS Obrero Total (%)", Valor = 10.67m },
                    new ParametroLey { Tipo = "Vacaciones", Nombre = "Días de vacaciones por cada 50 semanas", Valor = 12m },
                    new ParametroLey { Tipo = "ImpuestoRenta", Nombre = "Tramo 1 - Exento", Valor = 0m, LimiteInferior = 0m, LimiteSuperior = 922000m },
                    new ParametroLey { Tipo = "ImpuestoRenta", Nombre = "Tramo 2 - 10%", Valor = 10m, LimiteInferior = 922000m, LimiteSuperior = 1352000m },
                    new ParametroLey { Tipo = "ImpuestoRenta", Nombre = "Tramo 3 - 15%", Valor = 15m, LimiteInferior = 1352000m, LimiteSuperior = 2373000m },
                    new ParametroLey { Tipo = "ImpuestoRenta", Nombre = "Tramo 4 - 20%", Valor = 20m, LimiteInferior = 2373000m, LimiteSuperior = 4745000m },
                    new ParametroLey { Tipo = "ImpuestoRenta", Nombre = "Tramo 5 - 25%", Valor = 25m, LimiteInferior = 4745000m, LimiteSuperior = null }
                });
            }

            // 6. Estados de Solicitud (base para Integrante 3)
            var estadosCol = _database.GetCollection<BsonDocument>("estadosSolicitud");
            if (await estadosCol.CountDocumentsAsync(_ => true) == 0)
            {
                await estadosCol.InsertManyAsync(new[]
                {
                    new BsonDocument { { "nombre", "Pendiente" }, { "descripcion", "Solicitud recién creada, en espera de decisión." } },
                    new BsonDocument { { "nombre", "Aprobada" }, { "descripcion", "Solicitud aceptada por la jefatura." } },
                    new BsonDocument { { "nombre", "Rechazada" }, { "descripcion", "Solicitud denegada por la jefatura." } },
                    new BsonDocument { { "nombre", "Cancelada" }, { "descripcion", "Solicitud cancelada por el solicitante." } }
                });
            }
        }
    }
}
namespace NominaPro.API.Services
{
    /*
        Datos del usuario autenticado obtenidos exclusivamente de los claims del JWT.
    */
    public sealed record UsuarioContexto(
        string UsuarioId,
        string? EmpleadoId,
        string Rol,
        string? Nombre);

    /*
        Resultado uniforme de las operaciones del módulo de asistencia.
        Permite distinguir entre error de validación, recurso inexistente y
        falta de permisos sin lanzar excepciones de negocio.
    */
    public class ResultadoAsistencia<T>
    {
        public bool Exito { get; init; }
        public T? Data { get; init; }
        public string? Error { get; init; }
        public bool Prohibido { get; init; }
        public bool NoEncontrado { get; init; }

        public static ResultadoAsistencia<T> Ok(T data) => new() { Exito = true, Data = data };

        public static ResultadoAsistencia<T> Falla(string error) => new() { Error = error };

        public static ResultadoAsistencia<T> Prohibicion(string error) =>
            new() { Prohibido = true, Error = error };

        public static ResultadoAsistencia<T> Ausente(string error) =>
            new() { NoEncontrado = true, Error = error };
    }
}

# NominaPro-2026

## Planillas y liquidaciones

La API requiere .NET 10 y una conexión a MongoDB Atlas o a un replica set que admita transacciones. La aplicación Angular usa las versiones fijadas en `Frontend/package-lock.json`. Para desarrollo, la interfaz espera la API en `https://localhost:7017/api` y CORS permite `http://localhost:4200`. Configure MongoDB y una clave privada de al menos 32 bytes en `JwtSettings__SecretKey`. La creación del primer usuario en una base vacía requiere una contraseña privada de al menos 12 caracteres en `Bootstrap__AdminPassword`. Una base con usuarios existentes conserva sus cuentas.

RR.HH. puede crear planillas mensuales o quincenales, calcular el desglose, aprobarlo y registrar el pago. La segunda quincena toma la base imponible y la retención de la primera. La aprobación conserva una copia de los importes. Los informes y las boletas usan esa copia aunque cambien los catálogos. El empleado y la jefatura pueden descargar sus propias boletas.

La liquidación combina los salarios ya documentados con el salario pendiente. RR.HH. registra la fecha del primer día pendiente, los salarios anteriores al sistema correspondientes al ciclo de aguinaldo y, cuando corresponda, el promedio diario de los días sin historial. Los días con boleta se valoran con la remuneración registrada. La aprobación de la liquidación y la baja del empleado comparten una transacción.

Los PDF se guardan en un directorio privado. `Nomina__StoragePath` permite seleccionar un volumen persistente compartido entre instancias. La ruta predeterminada es `App_Data/comprobantes`, dentro del proyecto de la API. El generador usa Arial o DejaVu Sans. MongoDB conserva la referencia de cada archivo. Las descargas pasan por un endpoint autenticado.

Los importes usan los parámetros de ley del catálogo del equipo. Para una demostración evaluada se aplican las tasas que indique el docente. El API publica su contrato en `/openapi/v1.json` y el explorador en `/scalar/v1` en desarrollo.

Las pruebas del cálculo se ejecutan con `dotnet test Backend/NominaPro.Backend/NominaPro.Backend.slnx`. Desde `Frontend`, `npm ci`, `npm run build` y `npm test -- --watch=false` instalan las dependencias y comprueban la aplicación.

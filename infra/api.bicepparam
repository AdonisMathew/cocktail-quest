// Los valores de api.bicep. Salen de variables de entorno que completa deploy.yml:
// en este archivo no hay, ni tiene que haber, ninguna clave.
using './api.bicep'

param imagen = readEnvironmentVariable('IMAGEN')
param sufijoRevision = readEnvironmentVariable('SUFIJO_REVISION')
param connectionString = readEnvironmentVariable('NEON_CONNECTION_STRING')
param jwtKey = readEnvironmentVariable('JWT_KEY')

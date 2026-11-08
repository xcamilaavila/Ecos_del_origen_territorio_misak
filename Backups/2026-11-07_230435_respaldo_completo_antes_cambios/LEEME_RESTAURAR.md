# Respaldo completo del proyecto

Fecha de Colombia: 2026-11-07_230435. Estado: VERIFICADO.

`ProyectoCompleto.zip` contiene los archivos guardados en disco de Assets (incluidos todos los .meta, escenas, scripts, imágenes, voces, música, videos y recursos), Packages, ProjectSettings, UserSettings, .github, archivos de la raíz, otras carpetas de trabajo y el repositorio .git completo. Incluye archivos nuevos y modificaciones locales aún sin commit. Conserva 2338 archivos y 242 carpetas.

Se excluyeron únicamente estas carpetas de la raíz: .vs, Backups, Build, Builds, Library, Logs, MemoryCaptures, Obj, Recordings, Temp, build, builds, obj. Las cachés y archivos de trabajo de Unity/IDE se regeneran; Backups se excluye para evitar una copia recursiva. Los respaldos anteriores permanecen intactos. No se incluyen cambios sin guardar que estén solo en la memoria del Editor.

## Restaurar de forma segura

1. Cerrar Unity y los editores del proyecto.
2. Conservar este respaldo fuera de cualquier carpeta que se vaya a reemplazar.
3. Descomprimir ProyectoCompleto.zip en una carpeta nueva y vacía. No hace falta superponerlo sobre el proyecto modificado: una carpeta limpia evita conservar archivos agregados después de esta copia.
4. Abrir la carpeta restaurada desde Unity Hub con la versión de ProjectSettings/ProjectVersion.txt. Unity regenerará Library y los demás archivos temporales.
5. Tras revisar el proyecto restaurado, usar esa carpeta como proyecto de trabajo. El original y sus cambios posteriores siguen disponibles para comparación.

También se incluye `RestaurarEnCarpetaNueva.ps1`: verifica el archivo y extrae únicamente a una carpeta que no exista, sin borrar ni sobrescribir el proyecto actual. Se usa con el parámetro -Destino indicando la nueva carpeta.

## Verificación

Se comparó el SHA-256 de cada archivo original con la copia y se volvieron a leer todas las entradas del ZIP para comprobar su recuperación. `manifest.json` permite comprobar cada archivo; `verificacion.json` contiene el resultado y `SHA256SUMS.txt` el hash del ZIP completo. `EstadoGit.txt` registra el commit y las modificaciones locales al comenzar.

Este respaldo está en el mismo disco que el proyecto. Para conservarlo ante un fallo del disco, se puede copiar esta carpeta completa a otro disco.

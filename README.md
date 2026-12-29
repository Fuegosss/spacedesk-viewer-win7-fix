<h1 align="center">Spacedesk Viewer Fix (Windows 7)</h1>

<p align="center">Quita la <b>X</b> que parpadea a pantalla completa en <i>spacedesk Viewer for Windows 7</i>.</p>

<p align="center">
  <a href="https://github.com/Fuegosss/spacedesk-viewer-win7-fix/releases/latest"><img src="https://img.shields.io/github/v/release/Fuegosss/spacedesk-viewer-win7-fix?label=descargar&color=2f6fb3" alt="Descargar la última versión"></a>
  <img src="https://img.shields.io/badge/plataforma-Windows-0078d4" alt="Plataforma: Windows">
  <img src="https://img.shields.io/badge/C%23-.NET%20Framework%204-512bd4" alt="C#, .NET Framework 4">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licencia-MIT-green" alt="Licencia MIT"></a>
</p>

<p align="center"><img src="docs/antes-despues.svg" width="760" alt="Ilustración: antes, la X parpadea en la esquina; después, la pantalla queda limpia"></p>

> **English:** Small background tool that hides the flickering close (X) button shown in full screen by the spacedesk *Viewer for Windows 7*. Download the ZIP from [Releases](https://github.com/Fuegosss/spacedesk-viewer-win7-fix/releases/latest), extract it and run `INSTALAR.bat` on the device that runs the Viewer. Run `DESINSTALAR.bat` to remove it.

## El problema

Al usar una tablet o un PC viejo como segunda pantalla, el *Viewer for Windows 7* muestra en pantalla completa un botón de cerrar que parpadea sin parar. No encontré ninguna opción para ocultarlo, y en el [foro oficial](https://www.spacedesk.net/support-forum/topic/close-button-is-flickering-constantly/) el soporte lo reconoce como un fallo conocido de prioridad baja.

## Qué hace

- Oculta la X en cuanto el Viewer entra en pantalla completa y deja el botón como estaba al salir.
- Arranca solo con Windows y se controla desde un icono junto al reloj.
- Añade atajos para cerrar el Viewer, ya que la X deja de verse.
- **No modifica ningún archivo de spacedesk** y no se conecta a internet.

## Instalación

> Instálalo en el equipo donde usas el **Viewer** (el que hace de pantalla), no en el PC principal.

1. Descarga **`SpacedeskViewerFix.zip`** desde [Releases](https://github.com/Fuegosss/spacedesk-viewer-win7-fix/releases/latest).
2. Extrae la carpeta completa.
3. Haz doble clic en **`INSTALAR.bat`** y acepta el permiso de administrador.
4. Abre spacedesk Viewer y conéctate a pantalla completa.

Para actualizar, repite los mismos pasos con la versión nueva. Para quitarlo, ejecuta **`DESINSTALAR.bat`**.

## Uso

| Atajo | Acción |
|---|---|
| `Ctrl+Alt+H` | Mostrar u ocultar la X |
| `Ctrl+Alt+Q` | Cerrar spacedesk Viewer |
| `Ctrl+Alt+F` | Plan B: llenar la pantalla desde el modo ventana |

¿Sin teclado? Mantén pulsado el **icono del escudo** junto al reloj para abrir el mismo menú.

## Si la X sigue saliendo

Usa el plan B, que evita la pantalla completa de spacedesk:

1. Desactiva **Full screen upon connect** en los ajustes del Viewer.
2. Conéctate y deja el Viewer en modo ventana.
3. Pulsa `Ctrl+Alt+F`. Púlsalo otra vez para volver.

Si tampoco funciona, [abre un issue](https://github.com/Fuegosss/spacedesk-viewer-win7-fix/issues) y adjunta `C:\Program Files\SpacedeskViewerFix\registro.txt`. Revísalo antes: contiene nombres de procesos y medidas de ventanas del Viewer.

## Compatibilidad

| Entorno | Estado |
|---|---|
| Viewer for Windows 7 en una tablet con Windows 10 | El método se probó con el Viewer real |
| Viewer for Windows 7 en Windows 7 | Sin probar; requiere .NET Framework 4 |
| Viewer de Microsoft Store | No compatible |

"Windows 7" es el nombre de esa versión del Viewer. También se usa en equipos con Windows 10 que no pueden instalar la de Microsoft Store.

## Cómo funciona

La X es un botón normal de Windows colocado encima de la imagen. El programa detecta la ventana del Viewer, comprueba que cubre toda la pantalla y oculta solo ese botón pequeño.

El instalador:

- Compila `SpacedeskViewerFix.cs` en tu equipo con el compilador incluido en .NET Framework, así que puedes leer el código antes de instalarlo.
- Guarda el programa en `C:\Program Files\SpacedeskViewerFix`.
- Crea una tarea llamada "Spacedesk Viewer Fix" en el Programador de tareas para arrancarlo al iniciar sesión.

## Licencia

Código con licencia [MIT](LICENSE). Proyecto no oficial, sin relación con spacedesk ni con datronicsoft.

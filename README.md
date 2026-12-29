# Spacedesk Viewer Fix (Windows 7)

Quita el botón **X** que parpadea a pantalla completa en el *spacedesk Viewer for Windows 7*.

> **English:** Hides the flickering close (X) button that the spacedesk *Viewer for Windows 7* shows in full screen. Download the ZIP from [Releases](../../releases/latest), extract it and run `INSTALAR.bat` on the device that runs the Viewer.

Proyecto no oficial, sin relación con spacedesk ni datronicsoft. No modifica ningún archivo de spacedesk.

## Instalar

1. Descarga el ZIP desde [Releases](../../releases/latest) en el equipo donde usas el **Viewer** (la tablet o PC que hace de pantalla).
2. Extrae la carpeta completa.
3. Doble clic en **`INSTALAR.bat`** y acepta el permiso de administrador.
4. Abre spacedesk Viewer y conéctate a pantalla completa.

Arranca solo con Windows. El programa se compila en tu equipo a partir de `SpacedeskViewerFix.cs`, así que puedes leer el código antes de instalarlo.

Para quitarlo, ejecuta **`DESINSTALAR.bat`**.

## Controles

| Atajo | Acción |
|---|---|
| `Ctrl+Alt+H` | Mostrar u ocultar la X |
| `Ctrl+Alt+Q` | Cerrar spacedesk Viewer |
| `Ctrl+Alt+F` | Plan B: llena la pantalla desde el modo ventana |

Sin teclado, usa el icono del escudo junto al reloj.

## Si la X sigue saliendo

Desactiva "Full screen upon connect" en el Viewer, conéctate en modo ventana y pulsa `Ctrl+Alt+F`. Si tampoco funciona, abre un issue con `C:\Program Files\SpacedeskViewerFix\registro.txt`.

## Compatibilidad

- "Windows 7" es el nombre de esa versión del Viewer, que también se usa en Windows 10 cuando no se puede instalar la de Microsoft Store.
- El método se probó con el Viewer real en una tablet con Windows 10. En Windows 7 no está probado, y necesita .NET Framework 4.
- No es para el Viewer de Microsoft Store.

## Licencia

[MIT](LICENSE)

# Estación de soldadura XR · práctica E4

Proyecto de Ronald Salgado para TILE12. El usuario es un estudiante de taller que practica una secuencia preventiva y recibe una evaluación de su recorrido. La realidad mixta permite utilizar la mesa de la sala como referencia y ver el entorno. El resultado es didáctico y no certifica una unión física.

La entrega se instala como **Soldadura XR E4** (cl.taller.soldadurae4). Puede convivir con la versión anterior (cl.taller.soldaduravr).

## Inicio en Quest

1. Con el área despejada, inicia la aplicación y concede acceso a los datos de la sala si quieres usar superficies. El panel muestra los controles y el contador de FPS.
2. Mira al frente al iniciar. La estación aparece centrada a 64 cm y el tablero queda 57 cm por debajo de los ojos. Pulsa **A** en el mando derecho para centrar la estación según la mirada, incluso con un objeto en la mano. Una pulsación genera un tono, un impulso y el aviso «Posición ajustada». Si sujetas algo, suelta el gatillo antes de volver a soldar. El escenario inicial **Placas** tiene desactivado el ajuste de altura. En el escenario de altura la palanca derecha lo conserva solo mientras no se use una mesa escaneada.
3. Cuando la plataforma admita guardar el ancla, el panel lo indicará. Al volver a abrir, espera a la recuperación. Si no se localiza, utiliza A. Pulsa el stick derecho para alternar entre sala y taller virtual.
4. Pulsa el stick izquierdo para cambiar de escenario. Se reinicia la práctica. En altura, confirma con grip el bloque izquierdo (arnés) y luego el derecho (conexión). Es una simulación en el suelo, sin desplazamientos ni desniveles reales.
5. Acerca un mando a la máscara, mantén grip y llévala a la cara. Para retirarla usa grip con la mano libre junto al rostro. Con grip toma la antorcha. Centra su punta en la ranura y mantén el gatillo mientras recorres los tramos. Usa grip para cambiar placas.
6. Al completar el cordón, revisa el resultado en el panel. **B o Y** reinicia las cuatro placas y elimina infracciones. El botón no desequipa la máscara.

## Usar la mesa de la sala

1. En modo sala y con acceso espacial permitido, mantén X durante 1,2 segundos para solicitar el escaneo de Meta. Marca la superficie y sus límites como **Mesa** y guarda el espacio. Si la sala ya estaba configurada, puedes omitir este paso.
2. Suelta las herramientas y mira hacia la mesa. Pulsa X brevemente. Si hay varias mesas, se priorizan las cercanas y frente al usuario. Comprueba las dimensiones en el panel y espera el mensaje de colisión activa. Si falta una mesa, se oculta el taller y se abre la guía de tres puntos. Tras el escaneo del sistema, la aplicación reintenta la búsqueda durante unos segundos.
3. La placa recta cae desde 2,5 cm por encima del tablero. Toma otra placa, la máscara o la antorcha y suelta el grip sobre la superficie. Los objetos se apoyan por gravedad. B/Y restablece los objetos y el progreso.
4. A vuelve al centrado manual y desconecta la superficie real. X la selecciona otra vez. Al abrir de nuevo, un ancla puede recuperar la ubicación. Pulsa X para volver a vincular la geometría de la sala. Si se mueve el mueble, actualiza el escaneo.

### Medición manual en tres puntos

Con los mandos libres, pulsa X brevemente. Si no hay mesa detectada, usa el punto verde del mando derecho como referencia. Pulsa A sobre el extremo izquierdo del borde cercano, después sobre el extremo derecho y finalmente sobre el borde del fondo. Mantén la misma altura y usa una zona rectangular a tu alcance. La guía admite desde 56 × 31 cm. Un contorno verde muestra el tablero durante ocho segundos. Pulsa X durante la medición para cancelar. La medición utiliza el plano horizontal definido por los tres puntos y guarda las dimensiones junto al ancla si el visor permite persistencia.

El escaneo lo realiza el sistema del visor. La aplicación consulta planos horizontales clasificados como Table. La colisión usa el contorno triangulado y, si falta, el rectángulo del plano. La mesa virtual se desactiva mientras la real está seleccionada. La máscara y la antorcha usan cajas de colisión simplificadas al soltarlas. En Unity, Soldadura → Verificar colisiones de mesa comprueba una placa, un objeto y una caída fuera de los límites.

## Verificar el seguimiento sin caminar

Con el visor puesto, mira hacia abajo y vuelve a subir la cabeza. El panel debe quedar sobre la mesa y salir del centro de la vista al mirar la placa. Mueve cada mando y comprueba que el marcador acompaña la mano correspondiente. El izquierdo es celeste y el derecho naranja. El registro [Mandos] indica si cada Touch entrega una pose y si su centro está en el campo visual. El grip, el gatillo y el botón de reinicio se consultan por separado en cada dispositivo. Gira la cabeza unos grados y pulsa A una vez. Se desplaza el taller, mientras cámara y mandos comparten el origen de seguimiento. En el registro de Unity, [Vista] indica la inclinación y la posición vertical del panel respecto a la cámara. [Centrado] indica cuándo se aplica la recolocación.

## Prueba en PC

Abre el proyecto en Unity 6000.3.30f1 con Android Build Support, SDK, NDK y OpenJDK. El original a32abc6 usaba 6000.3.29f1. Espera la restauración de paquetes. En el menú Soldadura selecciona Abrir y probar práctica. En Game usa M para máscara, T para antorcha, clic para arco, 1–4 para placas, R para reiniciar, H para cambiar escenario y E dos veces para las verificaciones en altura. El ratón proyecta un punto con altura y ángulo fijos. Las pruebas de esas dos variables requieren mandos.

Para compilar selecciona Android y Soldadura → Compilar APK. El destino es Builds/SoldaduraQuest.apk. La configuración de OpenXR se aplica en Assets/Editor/QuestBuild.cs.

## Evaluación reproducible

Cada placa conserva sus muestras. Mientras hay contacto válido, máscara y gatillo, se acumula el tiempo en rango para cuatro variables. El eje de la boquilla se compara con la normal de la placa. El avance se mide como desplazamiento sobre la ranura en ventanas de al menos 0,1 s. La primera ventana arranca a velocidad cero. El quinto indicador resta 15 puntos por reanudar el arco, con mínimo cero.

| Indicador | Rango de entrenamiento |
| --- | --- |
| Inclinación respecto de la normal | Hasta 35° |
| Separación vertical local | −2 a 20 mm, incluidos 2 mm de tolerancia de seguimiento |
| Desviación lateral | Hasta 12 mm |
| Avance | 10 a 160 mm/s |

La técnica es el promedio entero de los cinco indicadores. Para aprobar se necesita cobertura completa, media ≥75, cada una de las cuatro variables temporales ≥50 %, cero episodios de arco sin máscara en esa placa y cero intentos sin completar la verificación en altura. Son umbrales configurables en el código, provisionales para mandos Touch. Los límites de contacto de FindContact son más amplios que los de puntuación. Fuera del contacto se interrumpe la muestra. El panel muestra tiempo de arco, no duración total.

## Mapa del proyecto

- WeldingPractice.cs coordina el visor, las manos, la máscara, los estados y el arco.
- WeldingPractice.Plates.cs transforma la punta a coordenadas locales y busca el tramo más cercano.
- WeldingPractice.Monitor.cs gestiona las muestras y las verificaciones en altura. PracticeScore.cs decide el resultado. Tests/ScoreTest.cs permite probarlo sin Unity.
- WeldingPractice.Room.cs usa AR Foundation con Unity OpenXR Meta para cámara, planos, malla y anclas. No incluye MRUK. La oclusión depende de geometría capturada y no detecta personas dinámicamente.
- WeldingPractice.Feedback.cs genera audio, impulsos, sombras aproximadas y muestras de rendimiento.

Consulta RENDIMIENTO.md antes de la demostración.

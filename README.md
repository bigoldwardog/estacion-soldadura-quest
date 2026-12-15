# Estación de soldadura XR · práctica E4

Proyecto de Ronald Salgado para TILE12. El usuario es un estudiante de taller que practica una secuencia preventiva y recibe una evaluación de su recorrido. La realidad mixta permite utilizar la mesa de la sala como referencia y ver el entorno. El resultado es didáctico y no certifica una unión física.

La entrega se instala como **Soldadura XR E4** (cl.taller.soldadurae4). Puede convivir con la versión anterior (cl.taller.soldaduravr).

## Inicio en Quest

1. Con el área despejada, inicia la aplicación y concede acceso a los datos de la sala si quieres usar superficies. El panel muestra los controles y el contador de FPS.
2. Mira al frente al iniciar. La estación aparece centrada a 64 cm y el tablero queda 57 cm por debajo de los ojos. Pulsa **A** en el mando derecho para centrar la estación según la mirada, incluso con un objeto en la mano. Una pulsación genera un tono, un impulso y el aviso «Posición ajustada». Si sujetas algo, suelta el gatillo antes de volver a soldar. Mueve la palanca derecha hacia arriba o abajo para ajustar la altura y suéltala para fijarla. **X** busca la mesa detectada más cercana. Comprueba la alineación física antes de empezar.
3. Cuando la plataforma admita guardar el ancla, el panel lo indicará. Al volver a abrir, espera a la recuperación. Si no se localiza, utiliza A. Pulsa el stick derecho para alternar entre sala y taller virtual.
4. Pulsa el stick izquierdo para cambiar de escenario. Se reinicia la práctica. En altura, confirma con grip el bloque izquierdo (arnés) y luego el derecho (conexión). Es una simulación en el suelo, sin desplazamientos ni desniveles reales.
5. Acerca un mando a la máscara, mantén grip y llévala a la cara. Para retirarla usa grip con la mano libre junto al rostro. Con grip toma la antorcha. Centra su punta en la ranura y mantén el gatillo mientras recorres los tramos. Usa grip para cambiar placas.
6. Al completar el cordón, revisa el resultado en el panel. **B o Y** reinicia las cuatro placas y elimina infracciones. El botón no desequipa la máscara.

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

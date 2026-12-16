# Estación de soldadura XR · práctica E4

Proyecto de Ronald Salgado para TILE12. El usuario es un estudiante de taller que practica una secuencia preventiva y recibe una evaluación de su recorrido. La realidad mixta permite utilizar la mesa de la sala como referencia y ver el entorno. El resultado es didáctico y no certifica una unión física.

La entrega se instala como **Soldadura XR E4** (cl.taller.soldadurae4). Puede convivir con la versión anterior (cl.taller.soldaduravr).

## Inicio en Quest

1. En el menú inicial pulsa **A** en el mando derecho para **Modo clásico** o **X** en el izquierdo para **Modo libre**. Para volver a elegir, cierra y abre la aplicación.
2. **Modo clásico** arranca en Placas con mesa virtual. A centra el taller. El clic derecho alterna el fondo virtual y la vista de sala. Las mesas de la habitación no se usan en este modo.
3. En modo clásico, el clic izquierdo cambia de escenario y reinicia la práctica. La palanca derecha ajusta la altura solo en el escenario de altura. Confirma con grip el arnés y después la conexión. Es una simulación en el suelo.
4. **Modo libre** busca una sala guardada y trabaja en Placas. X solicita la configuración de sala de Quest si falta. Mira hacia la mesa y sigue la guía. La búsqueda depende del acceso espacial y de los objetos que Meta entregue a la aplicación.
5. Acerca un mando a la máscara, mantén grip y llévala a la cara. Para retirarla usa grip con la mano libre junto al rostro. Con grip toma la antorcha. Centra su punta en la ranura y mantén el gatillo mientras recorres los tramos. Usa grip para cambiar placas.
6. Al completar el cordón, revisa el resultado en el panel. Mantener **B + Y** durante 1,5 segundos reinicia las cuatro placas y elimina infracciones. El botón no desequipa la máscara.

## Usar la mesa de la sala

1. En **Modo libre** concede acceso espacial y registra la mesa, las puertas y las ventanas en el asistente de Quest. Guarda la habitación. La aplicación consulta planos horizontales y verticales y volúmenes 3D. El visor debe proporcionar las clasificaciones correspondientes. La búsqueda también consulta la sala ya guardada si el asistente no se abre.
2. Las puertas y ventanas se rotulan sin colisión. Las mesas detectadas tienen superficie de apoyo. El taller se coloca en una mesa priorizando cercanía y dirección de la mirada. La mesa de trabajo usa el contorno del plano o un rectángulo cuando se obtiene un volumen. En la mesa de trabajo, pulsa la palanca izquierda para alternar Recta, Ángulo, Zigzag y Arco sin borrar los cordones. Pulsa la palanca derecha para recuperar la pistola y tómala con grip. Comprueba la caída de la placa y suelta un objeto sobre el tablero.
3. El visor muestra el contorno del suelo y paredes que devuelve Quest. Si falta una mesa, la búsqueda continúa. Pulsa A para iniciar la guía manual. Mira perpendicular al borde al comenzar. Lleva el punto verde del mando derecho al centro del borde más cercano. El rectángulo inicial de 100 × 60 cm es una estimación. Ajusta ancho y fondo con la palanca izquierda. **A** fija la mesa y **B** cancela.
4. Una vez fijada, A sola conserva la mesa. **B + Y** durante 1,5 s reinicia la práctica conservando la mesa. **A + X** durante 2 s libera la mesa. Pulsa y suelta X para solicitar el escaneo incluso con la mesa manual bloqueada. Si no se encuentra una mesa, se conserva la manual.

## Verificar el seguimiento sin caminar

Con el visor puesto, mira hacia abajo y vuelve a subir la cabeza. El panel debe quedar sobre la mesa y salir del centro de la vista al mirar la placa. Mueve cada mando y comprueba que el marcador acompaña la mano correspondiente. El izquierdo es celeste y el derecho naranja. El registro [Mandos] indica si cada Touch entrega una pose y si su centro está en el campo visual. El grip, el gatillo y el botón de reinicio se consultan por separado en cada dispositivo. En modo clásico, gira la cabeza unos grados y pulsa A una vez. Se desplaza el taller, mientras cámara y mandos comparten el origen de seguimiento. En el registro de Unity, [Vista] indica la inclinación y la posición vertical del panel respecto a la cámara. [Centrado] indica cuándo se aplica la recolocación.

## Prueba en PC

Abre el proyecto en Unity 6000.3.30f1 con Android Build Support, SDK, NDK y OpenJDK. El original a32abc6 usaba 6000.3.29f1. Espera la restauración de paquetes. En el menú Soldadura selecciona Abrir y probar práctica. En Game usa M para máscara, T para antorcha, clic para arco, 1–4 para placas, R para reiniciar, H para cambiar escenario y E dos veces para las verificaciones en altura. El ratón proyecta un punto con altura y ángulo fijos. Las pruebas de esas dos variables requieren mandos.

Para compilar selecciona Android y Soldadura → Compilar APK. El destino es Builds/SoldaduraQuest.apk. La configuración de OpenXR se aplica en Assets/Editor/QuestBuild.cs.

## Evaluación reproducible

Cada placa conserva sus muestras. Mientras hay contacto válido, máscara y gatillo, se acumula el tiempo en rango para cuatro variables. El eje de la boquilla se compara con la normal de la placa. El avance se mide como distancia acumulada sobre los tramos de la ranura en ventanas de al menos 0,1 s. La primera ventana arranca a velocidad cero. Los indicadores técnicos complementan las precauciones de máscara, arnés y conexión exigidas por la rúbrica E4. El quinto indicador resta 15 puntos por reanudar el arco, con mínimo cero.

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
- WeldingPractice.Room.cs usa MRUK 85 para mesas y oclusión de la habitación. OVRManager y OVRPassthroughLayer muestran el passthrough. AR Foundation con Unity OpenXR Meta conserva planos de respaldo y anclas persistentes. La oclusión depende de geometría capturada y no detecta personas dinámicamente.
- WeldingPractice.Feedback.cs genera audio, impulsos, sombras aproximadas y muestras de rendimiento.

Consulta RENDIMIENTO.md antes de la demostración.

## Rama de implementación E4

La rama `codex/e4-rubrica-completa` parte de `entrega-e4`. Usa Unity **6000.3.30f1**, MRUK **85.0.0** y Unity OpenXR Meta **2.7.0**. El origen de OpenXR conduce cámara y mandos. El Camera Rig de Meta proporciona a MRUK la referencia al mismo TrackingSpace, con su escritor de poses desactivado. World Lock de MRUK está desactivado para no mover el origen mientras AR Foundation localiza el ancla de la estación.

En modo libre se intenta recuperar el ancla guardada antes de buscar otra mesa. Si no se localiza o pertenece a un espacio lejano, queda disponible X para escanear y A para medir una mesa. La posición manual también se guarda como ancla si el visor ofrece el subsistema. Los mensajes distinguen guardado persistente y colocación local. Las mesas deben ofrecer al menos 90 × 55 cm para el área de trabajo. La colocación manual es una estimación que debe verificarse sobre el tablero.

MRUK usa la malla global para escribir profundidad. Si no hay malla, usa volúmenes y planos de suelo, techo o mesa disponibles. Las aberturas se conservan. Una malla de sala no garantiza ocultar manos o personas en movimiento.

### Comprobaciones sin visor

- `dotnet run --project Tests/ScoreTests.csproj` requiere SDK .NET 10 y comprueba puntuación y agregación de FPS.
- En Unity, `Soldadura → Verificar colisiones de mesa` prueba apoyo, borde y orientación. Ejecutar desde una escena vacía.
- La verificación automática de arranque se ejecuta con `Unity.exe -batchmode -projectPath <carpeta> -soldaduraDesktop -executeMethod E4Verification.Run -logFile <log>`. Escribe su resultado y una captura en `Verification/`.
- `Soldadura → Compilar APK` genera `Builds/SoldaduraQuest.apk`. El APK usa ARM64/IL2CPP y un identificador separado de la aplicación original.

### Evidencia en Quest

Se generan archivos en `Android/data/cl.taller.soldadurae4/files/Evidencia/`. Los CSV incluyen un segundo por ventana, frecuencia efectiva, calentamiento, FPS y tiempos de cuadro. Cada placa terminada genera un JSON con métricas y veredicto. `Tools/Recoger-Evidencia.ps1` copia estos archivos con ADB. `Tools/resumir_fps.py` resume las ventanas por fase, excluyendo los primeros cinco segundos.

Consulta [REQUISITOS-E4.md](REQUISITOS-E4.md) para la correspondencia entre código, pruebas y rúbrica. Los FPS sostenidos, la legibilidad en sala, la oclusión y la persistencia entre sesiones deben comprobarse con el casco.

### APK de entrega

[Descargar e instalar la versión 0.4.1](Entrega/README.md). Compilación Android verificada; pruebas físicas con Quest pendientes.

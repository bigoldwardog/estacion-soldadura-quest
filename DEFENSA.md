# Defensa de la estación de soldadura XR

## Recorrido de siete minutos

**0:00–0:45 · Problema.** Un estudiante puede terminar un cordón y, aun así, haber omitido una verificación preventiva. Mi proyecto separa la cobertura del recorrido, la calidad del movimiento y las infracciones. Así el alumno puede repetir la práctica y entender por qué falló.

**0:45–1:25 · Por qué realidad mixta.** Muestro la estación sobre la mesa del aula. El alumno utiliza una referencia física conocida y mantiene visible la sala. Si faltan datos de la sala, utilizo el mando derecho para situar el centro de trabajo. Indico qué vía estoy mostrando y qué funciones comprobé en este visor.

**1:25–2:50 · Demostración de seguridad.** Elijo la placa recta. Hago un intento breve sin máscara y muestro que la cobertura permanece en cero y el contador sube. Equipo la máscara. Explico que esa infracción impide aprobar aunque después complete la placa. Reinicio, muestro el recorrido con protección y comparo los indicadores. Si la demostración se alarga, recurro a la grabación.

**2:50–3:50 · Técnica.** Muestro que desviarme y avanzar demasiado rápido son errores distintos. Transformo la punta de la antorcha al espacio local de la placa. Proyecto ese punto sobre cada tramo y selecciono el más próximo. Por eso la placa puede girar sin que se pierda la referencia. El porcentaje de tramos cubiertos es independiente del tiempo en rango.

**3:50–4:35 · Segundo escenario.** Reabro la app, elijo modo clásico y pulso el stick izquierdo para entrar en Altura. Intento activar el arco antes de confirmar ambos controles. Enseño la infracción, reinicio y confirmo arnés y conexión con los bloques. Son comprobaciones simuladas. No evalúan la colocación física de un equipo real.

**4:35–5:35 · Arquitectura.** Explico cómo se conectan WeldingPractice, FindContact, MarkWeld y PracticeScore. La lógica de nota es independiente de Unity, lo que permite probarla con datos sintéticos. Las dos prácticas comparten interacción y cambian las condiciones de acceso al arco.

**5:35–6:25 · Rendimiento.** Muestro el overlay y la comparación que efectivamente haya medido. Identifico modelo, frecuencia y peor segundo. Si faltan datos, lo declaro. Explico por qué reutilicé chispas y materiales y cómo aproximé las sombras de contacto.

**6:25–7:00 · Conclusión.** La práctica permite repetir, observar un error y revisar la calidad del movimiento. Los umbrales son educativos y requieren validación profesional. Los resultados de las pruebas físicas se presentan únicamente cuando se hayan medido en el visor. El siguiente paso sería contrastar las tolerancias con ejercicios revisados por un instructor.

## Preguntas técnicas para ensayar

**¿Qué diferencia hay entre obtener 100 % y aprobar?** El 100 % indica que se cubrieron todos los segmentos. Para aprobar también exijo los mínimos de técnica y ausencia de infracciones.

**¿Cómo calculas la velocidad?** Mido la diferencia de distancia acumulada a lo largo de los tramos entre dos proyecciones sobre la ranura y la divido por el tiempo transcurrido en ventanas de al menos 100 ms. Volver hacia atrás entre dos muestras puede subestimar el recorrido; los intervalos son de al menos 100 ms. No utilizo desplazamiento por fotograma como velocidad.

**¿Por qué puntuar por tiempo?** Los intervalos entre fotogramas varían. Acumulo los segundos dentro de cada rango y los divido por el tiempo de arco válido. Un corte se contabiliza al reanudar.

**¿Qué pasa al mover la mesa?** Un ancla recuerda una ubicación espacial. No sigue de manera automática un mueble que alguien haya desplazado. En modo libre hay que liberar la mesa con A + X y medirla con A o volver a escanear con X.

**¿Qué tecnología usaste para la sala?** MRUK consulta las superficies y la malla global de la sala. La malla usa un shader que escribe profundidad. OVRManager y OVRPassthroughLayer muestran la sala. AR Foundation y Unity OpenXR Meta proporcionan anclas guardadas entre sesiones; los planos de AR Foundation sirven como respaldo. Se desactiva World Lock de MRUK para que solo el ancla de la estación controle su ubicación.

**¿Qué no demuestra la malla?** Un levantamiento de sala puede representar mesas y paredes. No garantiza la oclusión de manos o personas que se mueven después de capturarla.

**¿Cómo usaste asistencia de IA?** Identifico qué interacción desarrollé personalmente y qué cambios se generaron con ayuda. Demuestro la lógica de evaluación, sus pruebas y sus límites.

## Video de respaldo de dos minutos

- 0:00–0:20. Mostrar la sala, la colocación y el contador de FPS.
- 0:20–0:40. Intento sin máscara, infracción y reinicio.
- 0:40–1:15. Práctica protegida con métricas y resultado.
- 1:15–1:40. Altura y sus dos verificaciones.
- 1:40–2:00. Volver a abrir, comprobar posición y mostrar el resultado real. Si el visor no captura el fondo físico, explicarlo en la narración.

Antes de entregar, reproducir la grabación completa y comprobar que se leen los resultados.

## Mapa para explicar el código

```mermaid
flowchart LR
    XR[OpenXR: cabeza y mandos] --> Rig[TrackingSpace compartido]
    Rig --> Input[ReadHand y ContactPoint]
    Input --> Contact[FindContact: coordenadas de placa]
    Contact --> Score[Evaluate y PracticeScore]
    Score --> Coverage[MarkWeld: segmentos cubiertos]
    Coverage --> Result[Report: aprobado o rechazado]
    Result --> Feedback[Panel, sonido, vibración y JSON]
    MRUK[MRUK: habitación y mesas] --> Placement[Colocación de la estación]
    Anchor[ARAnchorManager: guardar y recuperar] --> Placement
    MRUK --> Depth[Malla que escribe profundidad]
```

El origen de seguimiento se conserva al recolocar la estación. Así, cámara y mandos mantienen el mismo espacio. El ancla mueve la estación; la malla de MRUK controla qué objetos virtuales quedan tapados.

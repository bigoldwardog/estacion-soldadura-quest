using System.Collections.Generic;
using UnityEngine;

public sealed partial class WeldingPractice
{
    private void BatchWorkshop()
    {
        // Only immutable meshes: grip targets, text, indicators, weld beads and room data stay out.
        var names = new HashSet<string>
        {
            "Piso", "Pared", "Zócalo", "Mesa", "Pata", "Refuerzo", "Borde de seguridad",
            "Soporte de placas", "Repisa", "Panel", "Estado sala"
        };
        var objects = new List<GameObject>();
        foreach (Transform part in transform)
            if (names.Contains(part.name) && part.TryGetComponent<MeshFilter>(out _) &&
                part.TryGetComponent<Renderer>(out _))
                objects.Add(part.gameObject);
        if (objects.Count > 0) StaticBatchingUtility.Combine(objects.ToArray(), gameObject);
        Debug.Log($"[Geometría] piezas fijas agrupadas={objects.Count}. Confirmar coste en Quest.");
    }
}

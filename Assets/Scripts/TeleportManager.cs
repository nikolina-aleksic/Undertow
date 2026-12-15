using System.Collections.Generic;
using UnityEngine;

public class TeleportManager : MonoBehaviour
{
    // Which case is applied when the scene starts
    [SerializeField] private int startCase = 0;

    // case number -> list of (teleport object name, destination object name)
    private readonly Dictionary<int, (string teleport, string destination)[]> cases =
        new Dictionary<int, (string teleport, string destination)[]>();

    private void Awake()
    {
        cases[0] = new[]
        {
            ("teleport_a1", "destination_a5"),
            ("teleport_a2", "destination_a4"),
            ("teleport_a3", "destination_b1"),
            ("teleport_a4", "destination_a2"),
            ("teleport_a5", "destination_a1"),

            ("teleport_b1", "destination_a3"),
            ("teleport_b2", "destination_c2"),
            ("teleport_b3", "destination_c4"),

            ("teleport_c2", "destination_b2"),
            ("teleport_c4", "destination_b3"),
        };

        cases[1] = new[]  //ono kad player treba da kruzi 
        {
            ("teleport_a1", "destination_a5"),
            ("teleport_a2", "destination_a4"),
            ("teleport_a3", "destination_b1"),
            ("teleport_a4", "destination_a2"),
            ("teleport_a5", "destination_a2"),  // BITNO !!!

            ("teleport_b1", "destination_a3"),
            ("teleport_b2", "destination_c2"),  // BITNO !!!
            ("teleport_b3", "destination_c4"),

            ("teleport_c2", "destination_b2"),
            ("teleport_c4", "destination_b3"),
        };
        cases[2] = new[]  // novi raspored
                           // ovde valjda nalazi kljuc u sobi 3
        {
            ("teleport_a1", "destination_a3"),
            ("teleport_a2", "destination_a4"),
            ("teleport_a3", "destination_a1"),
            ("teleport_a4", "destination_a2"),
            ("teleport_a5", "destination_b3"), 
            
            ("teleport_b1", "destination_b2"),
            ("teleport_b2", "destination_b1"),
            ("teleport_b3", "destination_a5"),

            ("teleport_c2", "destination_c4"),
            ("teleport_c4", "destination_c2"),
        };
        cases[3] = new[]
        {
            ("teleport_a1", "destination_b1"),
            ("teleport_a2", "destination_c4"), // izmena
            ("teleport_a3", "destination_a4"), // izmena
            ("teleport_a4", "destination_a3"), // izmena
            ("teleport_a5", "destination_b2"), // izmena

            ("teleport_b1", "destination_a1"),

            ("teleport_b2", "destination_a5"), // izmena
            // u sobi 5 triger koji pokrece  a2-b1

            ("teleport_b3", "destination_c2"), // izmena

            ("teleport_c2", "destination_b3"), // izmena
            ("teleport_c4", "destination_a2"), // izmena
        };
        cases[4] = new[]
        {
            ("teleport_a1", "destination_a3"),

            ("teleport_a2", "destination_b1"), // izmena
            // kljuc u sobi 1 --> triger

            ("teleport_a3", "destination_a5"),
            ("teleport_a4", "destination_b2"),
            ("teleport_a5", "destination_a3"),

            ("teleport_b1", "destination_a2"), // izmena

            ("teleport_b2", "destination_a5"),
            ("teleport_b3", "destination_c4"),

            ("teleport_c2", "destination_a4"),
            ("teleport_c4", "destination_b3"),
        };
        cases[5] = new[]
        {
            ("teleport_a1", "destination_b3"), // izmena
            ("teleport_a2", "destination_b1"),
            ("teleport_a3", "destination_a4"), // izmena
            ("teleport_a4", "destination_a3"), // izmena
            ("teleport_a5", "destination_a1"),

            ("teleport_b1", "destination_a5"),
            ("teleport_b2", "destination_c4"),
            ("teleport_b3", "destination_a1"), // izmena

            ("teleport_c2", "destination_b2"),
            ("teleport_c4", "destination_c2"),
        };
    }

    private void Start()
    {
        SetCase(startCase);
    }

    // for TriggerController -> onPlayerEnter (case number in the Inspector)
    public void SetCase(int caseNumber)
    {
        if (!cases.TryGetValue(caseNumber, out var links))
        {
            Debug.LogWarning($"[TeleportManager] Case {caseNumber} is not defined", this);
            return;
        }

        foreach (var link in links)
        {
            GameObject teleportObject = GameObject.Find(link.teleport);
            GameObject destinationObject = GameObject.Find(link.destination);

            if (teleportObject == null || destinationObject == null)
            {
                Debug.LogWarning($"[TeleportManager] Case {caseNumber}: could not find " +
                                 $"'{link.teleport}' or '{link.destination}'", this);
                continue;
            }

            TeleportController teleport = teleportObject.GetComponent<TeleportController>();
            if (teleport != null) teleport.SetDestination(destinationObject.transform);

        }

        Debug.Log("New case!");
    }
}
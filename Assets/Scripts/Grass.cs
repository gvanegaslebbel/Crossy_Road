using System.Collections.Generic;
using UnityEngine;

public class Grass : MonoBehaviour
{
    [SerializeField] private Transform treePrefabs;

    public HashSet<int> Init(float z)
    {
        transform.position = new Vector3(0, 0, z);

        HashSet<int> locations = new() { -6, 6 }; // Bloqueamos los bordes
        int numTrees = Random.Range(1, 5); // Genera de 1 a 4 árboles

        for (int i = 0; i < numTrees; i++)
        {
            int xPos;

            // Bucle que busca una posición que NO esté ocupada aún
            do
            {
                xPos = Random.Range(-5, 6);
            } while (locations.Contains(xPos));

            // Una vez encontrada una posición libre, la guardamos
            locations.Add(xPos);

            // Instanciamos el árbol
            Transform tree = Instantiate(treePrefabs, transform);
            tree.position = new Vector3(xPos, 0.2f, z);
        }

        return locations;
    }
}
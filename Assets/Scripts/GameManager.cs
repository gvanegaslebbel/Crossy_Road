using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    [Header("Game objects")]
    [SerializeField] private Transform character;
    [SerializeField] private Transform characterModel;
    [SerializeField] private Transform terrainHolder;
    [SerializeField] private TMPro.TextMeshProUGUI scoreText;

    [Header("UI")]
    [SerializeField] private GameObject startMenuUI;
    [SerializeField] private GameObject winMenuUI;

    [Header("Terrain objects")]
    [SerializeField] private Grass grassPrefabs;
    [SerializeField] private Road roadPrebas;

    [Header("Game parameters")]
    [SerializeField] private float moveDuration = 0.2f;
    [SerializeField] private int spawnDistance = 20;
    [SerializeField] private int scoreToWin = 50;

    enum GameState
    {
        StartMenu, // Estado para el menú de inicio
        Ready,
        Moving,
        Dead,
        Win
    }

    private GameState gameState;
    private Vector2Int characterPos;
    private int spawnLocation;
    private List<(float terrainHeight, HashSet<int> location, GameObject obj)> obstacles = new();
    private int score = 0;

    void Awake()
    {
        // Iniciamos en el menú
        gameState = GameState.StartMenu;

        if (startMenuUI != null) startMenuUI.SetActive(true);
        if (winMenuUI != null) winMenuUI.SetActive(false);
        if (scoreText != null) scoreText.gameObject.SetActive(false); // Ocultamos los puntos en el menú

        // Generamos el terreno inicial para que se vea de fondo
        spawnLocation = 0;
        for (int i = 0; i < spawnDistance; i++)
        {
            SpawnObstacle();
        }
    }

    private void NewLevel()
    {
        gameState = GameState.Ready;

        // Ocultamos el menú y mostramos la puntuación
        if (startMenuUI != null) startMenuUI.SetActive(false);
        if (scoreText != null) scoreText.gameObject.SetActive(true);

        //Reiniciar la posicion del personaje
        characterPos = new Vector2Int(0, -1);
        character.position = new Vector3(0, 0.2f, -1);
        character.GetComponent<Character>().Reset();

        //Resetear el contador de puntuacion 
        score = 0;
        scoreText.text = "0";

        //Remover el terreno
        obstacles.Clear();
        foreach (Transform child in terrainHolder)
        {
            Destroy(child.gameObject);
        }

        //Reiniciar nivel y regenerar
        spawnLocation = 0;
        for (int i = 0; i < spawnDistance; i++)
        {
            SpawnObstacle();
        }
    }

    private void SpawnObstacle()
    {
        float roadProbability = Mathf.Lerp(0.5f, 0.9f, spawnLocation / 250f);

        if (Random.value < roadProbability)
        {
            Road road = Instantiate(roadPrebas, terrainHolder);
            obstacles.Add((0.1f, road.Init(spawnLocation), road.gameObject));
            road.gameObject.name = $"{spawnLocation} - Road";
        }
        else
        {
            Grass grass = Instantiate(grassPrefabs, terrainHolder);
            obstacles.Add((0.2f, grass.Init(spawnLocation), grass.gameObject));
            grass.gameObject.name = $"{spawnLocation} - Grass";
        }


        spawnLocation++;
    }

    private bool InStartArea(Vector2Int location)
    {
        if ((location.y > -5) && (location.y < 0) && (location.x > -6) && (location.x < 6))
        {
            return true;
        }
        return false;
    }

    void Update()
    {
        // Lógica del menú de inicio
        if (gameState == GameState.StartMenu)
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                NewLevel();
            }
            return; // Evita que se ejecute el resto del código mientras estás en el menú
        }

        if (gameState == GameState.Ready)
        {
            Vector2Int moveDirection = Vector2Int.zero;

            if (Keyboard.current.upArrowKey.wasPressedThisFrame)
            {
                character.localRotation = Quaternion.identity;
                moveDirection.y = 1;
            }
            else if (Keyboard.current.downArrowKey.wasPressedThisFrame)
            {
                character.localRotation = Quaternion.Euler(0, 180, 0);
                moveDirection.y = -1;
            }
            else if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
            {
                character.localRotation = Quaternion.Euler(0, -90, 0);
                moveDirection.x = -1;
            }
            else if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
            {
                character.localRotation = Quaternion.Euler(0, 90, 0);
                moveDirection.x = 1;
            }

            if (moveDirection != Vector2Int.zero)
            {
                Vector2Int destination = characterPos + moveDirection;
                if (InStartArea(destination) || ((destination.y >= 0) && !obstacles[destination.y].location.Contains(destination.x)))
                {
                    characterPos = destination;
                    StartCoroutine(MoveCharacter());

                    if ((destination.y + 1) > score)
                    {
                        score = destination.y + 1;
                        scoreText.text = $"{score}";

                        if (score >= scoreToWin)
                        {
                            gameState = GameState.Win;
                            if (winMenuUI != null) winMenuUI.SetActive(true);
                        }
                    }
                }

                while (obstacles.Count < (characterPos.y + spawnDistance))
                {
                    SpawnObstacle();

                    int oldIndex = characterPos.y - spawnDistance;
                    if ((oldIndex >= 0) && (obstacles[oldIndex].obj != null))
                    {
                        Destroy(obstacles[oldIndex].obj);
                    }
                }

                if (characterPos.y < (score - 10))
                {
                    character.GetComponent<Character>().Kill(character.transform.position + new Vector3(0, 0.2f, 0.5f));
                }
            }
        }

        if ((gameState == GameState.Dead || gameState == GameState.Win) && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (winMenuUI != null) winMenuUI.SetActive(false); // Oculta el panel al reiniciar
            NewLevel();
        }

        //Seguimiento de camara
        Vector3 cameraPosition = new(character.position.x + 2, 4, character.position.z - 3);
        cameraPosition.x = Mathf.Clamp(cameraPosition.x, -1, 5);
        Camera.main.transform.position = cameraPosition;
    }

    private IEnumerator MoveCharacter()
    {
        gameState = GameState.Moving;
        float elapsedTime = 0f;

        float yHeight = 0.2f;
        if (characterPos.y >= 0)
        {
            yHeight = obstacles[characterPos.y].terrainHeight;
        }

        Vector3 startPos = character.position;
        Vector3 endPos = new(characterPos.x, yHeight, characterPos.y);

        Quaternion startRotation = characterModel.localRotation;

        while (elapsedTime < moveDuration)
        {
            float percent = elapsedTime / moveDuration;

            Vector3 newPos = Vector3.Lerp(startPos, endPos, percent);
            //Saltitos del personaje
            newPos.y = yHeight + (0.5f * Mathf.Sin(Mathf.PI * percent));
            character.position = newPos;

            //Rotacion del personaje
            Vector3 rotation = characterModel.localRotation.eulerAngles;
            characterModel.localRotation = Quaternion.Euler(-5f * Mathf.PI * Mathf.Cos(Mathf.PI * percent), rotation.y, rotation.z);

            elapsedTime += Time.deltaTime;

            yield return null;
        }

        character.position = endPos;
        characterModel.localRotation = startRotation;
        if (gameState == GameState.Moving)
        {
            gameState = GameState.Ready;
        }
    }

    public void PlayerCollision()
    {
        gameState = GameState.Dead;
    }
}
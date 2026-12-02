using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    [SerializeField] private const GameObject botPrefab = default;
    [SerializeField] private Transform[] _pos = default;
    private GameObject _joinObj;
    [SerializeField] private GameObject _resultPanel;
    [SerializeField] private TextMeshProUGUI _resultText;

    private Dictionary<GameObject,int> _activePlayers = new();
    private List<GameObject> _playerList = new();
    private List<GameObject> _botList = new();

    void Awake()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (JoinDataHolder.Instance == null) { return; }
        //DontDestroyObjectを取得
        _joinObj = JoinDataHolder.Instance.gameObject;

        //インスタンスで保持しているPlayer情報を取得
        IReadOnlyDictionary<GameObject,int> players = JoinDataHolder.Instance.GetPlayerData;

        foreach(KeyValuePair<GameObject,int> player in players)
        {
            player.Key.transform.position = _pos[player.Value - 1].position;
            player.Key.transform.rotation = _pos[player.Value - 1].rotation;
            foreach (Transform child in player.Key.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.SetActive(true);
            }
        }
        int i = players.Count;
        while(i < _pos.Length)
        {
            GameObject bot = Instantiate(botPrefab, _pos[i].position, _pos[i].rotation);
            JoinDataHolder.Instance.SetPlayerData(bot, i + 1);
            _botList.Add(bot);
            i++;
        }

        _ActivePlayers = new Dictionary<GameObject,int>(JoinDataHolder.Instance.GetPlayerData);
        Time.timeScale = 1.0f;
    }

    private void Update()
    {
        List<GameObject> deadPlayers = new();
        Debug.Log(Time.timeScale);
        foreach (KeyValuePair<GameObject,int> p in _ActivePlayers)
        {
            HitController life = p.Key.GetComponent<HitController>();

            if (life != null && !life.IsAlive)
            {
                deadPlayers.Add(p.Key);
            }
        }

        foreach (GameObject player in deadPlayers)
        {
            _ActivePlayers.Remove(player);
        }

        if (_ActivePlayers.Count == 1)
        {
            foreach (KeyValuePair<GameObject,int> p in _ActivePlayers)
            {
                _resultText.text = $"Win: {p.Key.name.Replace("(Clone)", "")}{p.Value}";
                _resultPanel.SetActive(true);
                Time.timeScale = 0.0f;
            }
        }
    }

    public void OnReset()
    {
        string currentScene = SceneManager.GetActiveScene().name;
        if (JoinDataHolder.Instance != null)
        {
            foreach (GameObject bot in _botList)
            {
                JoinDataHolder.Instance.RemoveBotData(bot);
            }
        }
        SceneManager.LoadScene(currentScene);
    }

    public void OnTitle()
    {
        foreach(KeyValuePair<GameObject,int> p in JoinDataHolder.Instance.GetPlayerData)
        {
            Destroy(p.Key);
        }
        Destroy(_joinObj);
        SceneManager.LoadScene("JoinScene");
    }
}

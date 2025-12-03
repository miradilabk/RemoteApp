using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using FishNet;
using FishNet.Managing;
using FishNet.Transporting;
using FishNet.Transporting.Tugboat;
using RemotePackage;
using TMPro;
using UnityEngine.Networking;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class RemoteClient : MonoBehaviour
{
    public RemoteControlItem controlItem;
    public Transform container;
    public string[] commands;
    public List<RemoteControlItem> controls;
    public GameObject ipContainer;
    public TMP_InputField ipInputField;
    public TMP_InputField inputField;
    public float interval = 1;
    public RectTransform safeAreaRoot;
    public NetworkManager networkManager;
    public Tugboat tugboat;
    private float _timer = 0;

    private void Awake()
    {
        FitSafeArea();
    }

    private void FitSafeArea()
    {
        Rect safeArea = Screen.safeArea;

        Vector2 anchorMin = safeArea.position;
        Vector2 anchorMax = safeArea.position + safeArea.size;

        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;
        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;

        safeAreaRoot.anchorMin = anchorMin;
        safeAreaRoot.anchorMax = anchorMax;
    }
    private void Start()
    {
#if UNITY_IOS
        //make a dummy http request
        StartCoroutine(TriggerCellularPermissionPrompt());
#endif
        if (PlayerPrefs.HasKey("ip"))
        {
            ipInputField.text = PlayerPrefs.GetString("ip");
            ConnectToIP();
        }
        else
        {
            ipInputField.text = "";
        }
        tugboat.OnClientConnectionState += TugboatOnOnClientConnectionState;
        InstanceFinder.ClientManager.RegisterBroadcast<MessageBroadcast>(OnServerMessage);
    }
    
    IEnumerator TriggerCellularPermissionPrompt()
    {
        // Lightweight, safe request to Apple or your own endpoint
        UnityWebRequest request = UnityWebRequest.Get("https://www.apple.com/library/test/success.html");
        yield return request.SendWebRequest();

        // Optional: Log result
        if (request.result == UnityWebRequest.Result.Success)
            Debug.Log("Successfully triggered network access.");
        else
            Debug.LogWarning("Network access attempt failed: " + request.error);
    }
    
    public void CloseConnection()
    {
        if (networkManager.IsClientStarted)
        {
            tugboat.StopConnection(false);
            ipContainer.SetActive(true);
        }
    }
    
    public void ConnectToIP()
    {
        CloseConnection();
        tugboat.SetClientAddress(ipInputField.text);
        networkManager.ClientManager.StartConnection();
        Debug.LogError($"connecting to {ipInputField.text}");
    }

    private void TugboatOnOnClientConnectionState(ClientConnectionStateArgs stateArgs)
    {
        if (stateArgs.ConnectionState == LocalConnectionState.Started)
        {
            Debug.Log("Connected");
            SendCustomMessageToServer("Remote Connected");
            MainThreadDispatcher.RunOnMainThread(delegate
            {
                PlayerPrefs.SetString("ip", ipInputField.text);
                ipContainer.SetActive(false);
            });
        }
    }

    private void OnServerMessage(MessageBroadcast msg, Channel channel)
    {
        MainThreadDispatcher.RunOnMainThread(() =>
        {
            Debug.Log($"server says: {msg.message}");
            commands = msg.message.Split(';');
            for (int i = 0; i < commands.Length; i++)
            {
                int ii = i;
                if (controls.Count <= i)
                {
                    controls.Add(Instantiate(controlItem, container));
                    controls[i].onValueChange += OnControlOperated;
                }

                var data = commands[i].Split(':');
                if (data.Length > 1 && data[1].StartsWith("slider"))
                {
                    string[] vec = data[1].Substring(7).TrimEnd(')').Split(',');
                    bool wholeNumber = !data[1].Contains('.');
                    controls[i].Init(true, 
                        new Vector3(float.Parse(vec[0]), float.Parse(vec[1]), float.Parse(vec[2])),
                        data[0], wholeNumber);
                }
                else
                {
                    controls[i].Init(false, 
                        Vector3Int.zero, 
                        commands[i]);
                }
            }
        });
    }

    private void OnControlOperated(string commandName, string extraMsg)
    {
        string msg = commandName;
        if (extraMsg.Length > 0)
        {
            msg += $":{extraMsg}";
        }
        SendCustomMessageToServer(msg);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            SendCustomMessageToServer("testing");
        }

        if (networkManager.IsClientStarted && (commands == null || commands.Length == 0))
        {
            _timer += Time.deltaTime;
            if (_timer >= interval)
            {
                _timer = 0;
                SendCustomMessageToServer("request controls");
            }
        }
    }

    public void SendCustomMessageToServer(string message)
    {
        MessageBroadcast messageBroadcast = new MessageBroadcast() { message = message };
        InstanceFinder.ClientManager.Broadcast(messageBroadcast);
    }
    public void SendInputMessageToServer()
    {
        SendCustomMessageToServer(inputField.text);
    }
    
    private void OnDestroy()
    {
        if (tugboat != null && networkManager.IsClientStarted)
        {
            CloseConnection();
            InstanceFinder.ClientManager.UnregisterBroadcast<MessageBroadcast>(OnServerMessage);
        }
    }
}
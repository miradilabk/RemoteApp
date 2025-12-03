using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Net;
using FishNet;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using FishNet.Transporting.Tugboat;
using JetBrains.Annotations;
using RemotePackage;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RemoteServer : MonoBehaviour
{
    public static RemoteServer instance;
    public delegate void MsgAction(string msg);
    public static MsgAction onRemoteMessageReceived;
    public string commands;
    public TextMeshProUGUI text;
    public TextMeshProUGUI ipText;
    public NetworkManager networkManager;
    public Tugboat tugboat;
    
    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        DontDestroyOnLoad(gameObject);
        networkManager.ServerManager.StartConnection();
        networkManager.ServerManager.OnAuthenticationResult += ServerManagerOnOnAuthenticationResult;
        if (ipText)
            ipText.text = GetLocalIPv4();
        InstanceFinder.ServerManager.RegisterBroadcast<MessageBroadcast>(OnMessageReceived);
        Debug.LogError("Server started");
    }

    private void ServerManagerOnOnAuthenticationResult(NetworkConnection connection, bool success)
    {
        if (success)
        {
            InstanceFinder.ServerManager.Broadcast(new MessageBroadcast(){message = instance.commands});
        }
    }

    private void OnMessageReceived(NetworkConnection connection, MessageBroadcast broadcast, Channel channel)
    {
        var msg = broadcast.message;
        if (msg == "request controls")
        {
            InstanceFinder.ServerManager.Broadcast(new MessageBroadcast(){message = instance.commands});
        }
        Debug.Log(msg+" received");
        if (text)
            text.text = msg;
        onRemoteMessageReceived?.Invoke(msg);
    }

    public string GetLocalIPv4()
    {
        return Dns.GetHostEntry(Dns.GetHostName())
            .AddressList.First(
                f => f.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            .ToString();
    }
    
    private void OnDestroy()
    {
        networkManager.ServerManager.StopConnection(true);
        //InstanceFinder.ServerManager.UnregisterBroadcast<MessageBroadcast>(OnMessageReceived);
    }
}
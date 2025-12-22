using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
public class HostUI : MonoBehaviour
{
    [SerializeField] Button serverBtn;
    [SerializeField] Button hostBtn;
    [SerializeField] Button clientBtn;

    private void Awake()
    {
        serverBtn.onClick.AddListener(() => { Unity.Netcode.NetworkManager.Singleton.StartServer(); });
        hostBtn.onClick.AddListener(() => { Unity.Netcode.NetworkManager.Singleton.StartServer(); });
        clientBtn.onClick.AddListener(() => { Unity.Netcode.NetworkManager.Singleton.StartServer(); });
    }
}

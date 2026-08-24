using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bảng cài đặt âm thanh:
/// - Mở / đóng Settings
/// - Điều chỉnh nhạc nền
/// - Điều chỉnh hiệu ứng
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject panel;

    [Header("Thanh trượt")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("Chữ hiển thị % (không bắt buộc)")]
    [SerializeField] private Text musicValueText;
    [SerializeField] private Text sfxValueText;

    private void Awake()
    {
        // Nếu không kéo Panel vào Inspector,
        // mặc định dùng chính GameObject này.
        if (panel == null)
        {
            panel = gameObject;
        }
    }
    private void OnEnable()
    {
        if (AudioManager.Instance != null)
        {
            if (musicSlider != null)
            {
                musicSlider.SetValueWithoutNotify(
                    AudioManager.Instance.MusicVolume
                );
            }

            if (sfxSlider != null)
            {
                sfxSlider.SetValueWithoutNotify(
                    AudioManager.Instance.SfxVolume
                );
            }
        }

        if (musicSlider != null)
        {
            musicSlider.onValueChanged.AddListener(HandleMusicChanged);
        }

        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.AddListener(HandleSfxChanged);
        }

        RefreshLabels();
    }

    private void OnDisable()
    {
        if (musicSlider != null)
        {
            musicSlider.onValueChanged.RemoveListener(HandleMusicChanged);
        }

        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.RemoveListener(HandleSfxChanged);
        }
    }

    public void OpenSettings()
    {
        panel.SetActive(true);
    }

    public void CloseSettings()
    {
        panel.SetActive(false);
    }

    private void HandleMusicChanged(float value)
    {
        AudioManager.Instance?.SetMusicVolume(value);
        RefreshLabels();
    }

    private void HandleSfxChanged(float value)
    {
        AudioManager.Instance?.SetSfxVolume(value);
        RefreshLabels();
    }

    private void RefreshLabels()
    {
        if (musicValueText != null && musicSlider != null)
        {
            musicValueText.text =
                Mathf.RoundToInt(musicSlider.value * 100f) + "%";
        }

        if (sfxValueText != null && sfxSlider != null)
        {
            sfxValueText.text =
                Mathf.RoundToInt(sfxSlider.value * 100f) + "%";
        }
    }
}
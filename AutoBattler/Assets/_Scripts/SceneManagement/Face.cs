using UnityEngine;
using UnityEngine.UI;

public class FaceSelector : MonoBehaviour
{
    public Image hairImage;
    public Image eyesImage;
    public Image earsImage;
    public Image noseImage;
    public Image mouthImage;

    public Sprite[] hairOptions;
    public Sprite[] eyesOptions;
    public Sprite[] earsOptions;
    public Sprite[] noseOptions;
    public Sprite[] mouthOptions;

    private int hairIndex = 0;
    private int eyesIndex = 0;
    private int earsIndex = 0;
    private int noseIndex = 0;
    private int mouthIndex = 0;

    private void Start()
    {
        RefreshAll();
    }

    void RefreshAll()
    {
        if (hairImage != null && hairOptions != null && hairOptions.Length > 0)
            hairImage.sprite = hairOptions[hairIndex];

        if (eyesImage != null && eyesOptions != null && eyesOptions.Length > 0)
            eyesImage.sprite = eyesOptions[eyesIndex];

        if (earsImage != null && earsOptions != null && earsOptions.Length > 0)
            earsImage.sprite = earsOptions[earsIndex];

        if (noseImage != null && noseOptions != null && noseOptions.Length > 0)
            noseImage.sprite = noseOptions[noseIndex];

        if (mouthImage != null && mouthOptions != null && mouthOptions.Length > 0)
            mouthImage.sprite = mouthOptions[mouthIndex];
    }

    public void NextHair()
    {
        if (hairImage == null || hairOptions == null || hairOptions.Length == 0) return;
        hairIndex = (hairIndex + 1) % hairOptions.Length;
        hairImage.sprite = hairOptions[hairIndex];
    }

    public void PrevHair()
    {
        if (hairImage == null || hairOptions == null || hairOptions.Length == 0) return;
        hairIndex = (hairIndex - 1 + hairOptions.Length) % hairOptions.Length;
        hairImage.sprite = hairOptions[hairIndex];
    }

    public void NextEyes()
    {
        if (eyesImage == null || eyesOptions == null || eyesOptions.Length == 0) return;
        eyesIndex = (eyesIndex + 1) % eyesOptions.Length;
        eyesImage.sprite = eyesOptions[eyesIndex];
    }

    public void PrevEyes()
    {
        if (eyesImage == null || eyesOptions == null || eyesOptions.Length == 0) return;
        eyesIndex = (eyesIndex - 1 + eyesOptions.Length) % eyesOptions.Length;
        eyesImage.sprite = eyesOptions[eyesIndex];
    }

    public void NextEars()
    {
        if (earsImage == null || earsOptions == null || earsOptions.Length == 0) return;
        earsIndex = (earsIndex + 1) % earsOptions.Length;
        earsImage.sprite = earsOptions[earsIndex];
    }

    public void PrevEars()
    {
        if (earsImage == null || earsOptions == null || earsOptions.Length == 0) return;
        earsIndex = (earsIndex - 1 + earsOptions.Length) % earsOptions.Length;
        earsImage.sprite = earsOptions[earsIndex];
    }

    public void NextNose()
    {
        if (noseImage == null || noseOptions == null || noseOptions.Length == 0) return;
        noseIndex = (noseIndex + 1) % noseOptions.Length;
        noseImage.sprite = noseOptions[noseIndex];
    }

    public void PrevNose()
    {
        if (noseImage == null || noseOptions == null || noseOptions.Length == 0) return;
        noseIndex = (noseIndex - 1 + noseOptions.Length) % noseOptions.Length;
        noseImage.sprite = noseOptions[noseIndex];
    }

    public void NextMouth()
    {
        if (mouthImage == null || mouthOptions == null || mouthOptions.Length == 0) return;
        mouthIndex = (mouthIndex + 1) % mouthOptions.Length;
        mouthImage.sprite = mouthOptions[mouthIndex];
    }

    public void PrevMouth()
    {
        if (mouthImage == null || mouthOptions == null || mouthOptions.Length == 0) return;
        mouthIndex = (mouthIndex - 1 + mouthOptions.Length) % mouthOptions.Length;
        mouthImage.sprite = mouthOptions[mouthIndex];
    }
}
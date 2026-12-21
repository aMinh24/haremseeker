using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CountDownTimer : MonoBehaviour
{

    public TextMeshProUGUI label;
    public Sprite frame;
    public Color idleLabelColor;
    public Sprite alertFrame;
    public Color alertLabelColor;
    public Sprite completeFrame;
    public int secondBeforeAlert = 3;

    public void Complete()
    {
        GetComponent<Image>().sprite = completeFrame;
        label.gameObject.SetActive(false);
    }

    public IEnumerator CountDown(int from, Action cb)
    {
        int current = from;
        yield return new WaitForEndOfFrame();

        label.gameObject.SetActive(true);
        while (current > 0)
        {
            if (current <= secondBeforeAlert)
            {
                alertLabelColor.a = 1f;
                label.color = alertLabelColor;
                GetComponent<Image>().sprite = alertFrame;
            }
            else
            {
                idleLabelColor.a = 1f;
                label.color = idleLabelColor;
                GetComponent<Image>().sprite = frame;
            }
            label.text = current.ToString();
            current -= 1;
            yield return new WaitForSeconds(1);
        }

        cb();
    }
}
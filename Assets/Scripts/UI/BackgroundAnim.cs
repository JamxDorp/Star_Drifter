using GLTFast.Schema;
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEngine.RuleTile.TilingRuleOutput;

public class BackgroundAnim : MonoBehaviour
{
    public float bgspeed = 0.67f;
    private string BG = "BG1";
    private void Awake()
    {
        if (Convert.ToString(this.name) != BG)
        {
            gameObject.SetActive(false);
        }
    }
    public void Update()
    {
        transform.Translate((-bgspeed / 1000), (bgspeed / 1000), 0);
        Vector3 position = transform.position;
        if (position.y >= 16)
        {
            transform.position = new Vector3(0f, 0f, 0f);
        }
    }
}

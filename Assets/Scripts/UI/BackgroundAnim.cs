using GLTFast.Schema;
using UnityEngine;
using static UnityEngine.RuleTile.TilingRuleOutput;

public class BackgroundAnim : MonoBehaviour
{
    public float bgspeed = 0.67f;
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

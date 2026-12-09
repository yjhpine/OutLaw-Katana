using System.Collections;
using UnityEngine;

namespace OutlawKatana
{
    /// <summary>테스트 씬 전용. 죽은 유닛을 제자리에 되살리고 플레이어 체력을 화면에 표시한다.</summary>
    public sealed class SandboxDirector : MonoBehaviour
    {
        [SerializeField] private Health player;
        [SerializeField] private Health[] units;
        [SerializeField] private float respawnDelay = 2f;

        private void Start()
        {
            foreach (Health unit in units)
            {
                Health captured = unit;
                Vector3 spawnPoint = unit.transform.position;
                unit.Died += () => StartCoroutine(Respawn(captured, spawnPoint));
            }
        }

        private IEnumerator Respawn(Health unit, Vector3 spawnPoint)
        {
            unit.gameObject.SetActive(false);
            yield return new WaitForSeconds(respawnDelay);

            unit.transform.position = spawnPoint;
            unit.Restore();
            unit.gameObject.SetActive(true);
        }

        private void OnGUI()
        {
            if (player == null)
            {
                return;
            }

            GUI.Label(new Rect(12f, 10f, 300f, 24f), "HP " + player.Current + " / " + player.Max);
        }
    }
}

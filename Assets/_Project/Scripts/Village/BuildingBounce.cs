// 역할: 건물을 짓거나 레벨을 올린 순간 건물이 살짝 튀어 올랐다 내려앉게 한다(눌렀을 때 눈에 보이는 결과).
// 붙이는 곳: VillageScreen이 건물 그림 오브젝트마다 스스로 붙인다. 연출 Update는 움직이는 건물 자신에 둔다 (작업 규칙 2번).
// 크기를 늘리지 않고 위치만 움직인다(픽셀이 일그러지지 않게, 작업 규칙 10번).
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class BuildingBounce : MonoBehaviour
    {
        [SerializeField, Tooltip("튀어 오르는 높이(타일). 1픽셀 = 1/16타일")] private float height = 0.25f;
        [SerializeField, Tooltip("한 번 튀는 데 걸리는 시간(초)")] private float duration = 0.35f;

        private Vector3 restPosition;
        private float time = -1f;

        private void Awake()
        {
            restPosition = transform.localPosition;
        }

        public void Play()
        {
            time = 0f;
        }

        private void Update()
        {
            if (time < 0f) return;
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / duration);
            // 위로 올랐다가 내려오는 반원. 픽셀 단위로 끊어 떨림 없이 움직인다.
            float up = Mathf.Sin(t * Mathf.PI) * height;
            up = Mathf.Round(up * Units.PixelsPerUnit) / Units.PixelsPerUnit;
            transform.localPosition = restPosition + new Vector3(0, up, 0);
            if (t >= 1f)
            {
                transform.localPosition = restPosition;
                time = -1f;
            }
        }
    }
}

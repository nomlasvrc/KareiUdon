using TMPro;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Network;
using VRC.SDKBase;
using VRC.Udon;

namespace KareiUdon
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class KareiUdon : UdonSharpBehaviour
    {
        [Space]
        [SerializeField] private Slider usageSlider;
        [SerializeField] private TextMeshProUGUI usageText;
        [SerializeField] private TextMeshProUGUI usageLimitText;

        [Space]
        [SerializeField] private Slider bytesInSlider;
        [SerializeField] private TextMeshProUGUI bytesInAverageText;
        [SerializeField] private TextMeshProUGUI bytesInMaxText;
        [Space]
        [SerializeField] private Slider bytesOutSlider;
        [SerializeField] private TextMeshProUGUI bytesOutAverageText;
        [SerializeField] private TextMeshProUGUI bytesOutMaxText;
        [Space]
        [SerializeField] private Slider bytesIOSlider;
        [Space]
        [SerializeField] private GameObject targetObject;
        [SerializeField] private Slider objectSlider;
        [SerializeField] private TextMeshProUGUI objectAverageText;
        [SerializeField] private TextMeshProUGUI objectMaxText;
        [Space]
        [SerializeField] private TextMeshProUGUI allDataText;
        private float bytesPerSecondMax = 0f;

        private VRCPlayerApi local;
        private const float updateInterval = 1f;
        private const string greenColor = "#72ef75";
        private const string redColor = "#f05656";

        #region Udon Properties
        /// <summary>
        /// 現在使用中の許可された出力データスループットの平均値。
        /// </summary>
        private float ThroughputPercentage => Stats.ThroughputPercentage;

        /// <summary>
        /// サーバーへの往復時間（ラウンドトリップ）の統計的分散。
        /// </summary>
        private float RoundTripVariance => Stats.RoundTripVariance;

        /// <summary>
        /// 1秒あたりに受信された最大バイト数。
        /// </summary>
        private float BytesInMax => Stats.BytesInMax;

        /// <summary>
        /// 1秒あたりに送信された最大バイト数。
        /// </summary>
        private float BytesOutMax => Stats.BytesOutMax;

        /// <summary>
        /// 1秒あたりに送信されたバイト数の移動平均。
        /// </summary>
        private float BytesOutAverage => Mathf.Max(0, Stats.BytesOutAverage);

        /// <summary>
        /// 1秒あたりに受信されたバイト数の移動平均。
        /// </summary>
        private float BytesInAverage => Mathf.Max(0, Stats.BytesInAverage);

        /// <summary>
        /// ネットワークティックごとの欠落サンプル数の平均（ヒッチの頻度）。
        /// </summary>
        private float HitchesPerNetworkTick => Stats.HitchesPerNetworkTick;

        /// <summary>
        /// 送信キューに滞留しているメッセージの度合い（混雑度の指標）。
        /// </summary>
        private float Suffering => Stats.Suffering;

        /// <summary>
        /// 現在のインスタンスに滞在している時間（秒）。
        /// </summary>
        private float TimeInRoom => Stats.TimeInRoom;
        #endregion
        void Start()
        {
            local = Networking.LocalPlayer;
            SendCustomEventDelayedSeconds(nameof(UpdateNetworkRequest), updateInterval);
        }

        private void UpdateNetwork()
        {
            bool isNetworkSettled = Networking.IsNetworkSettled;
            bool isClogged = Networking.IsClogged;

            bytesInSlider.maxValue = BytesInMax;
            bytesInSlider.value = BytesInAverage;
            bytesInAverageText.text = TS(BytesInAverage);
            bytesInMaxText.text = TS(BytesInMax);

            bytesOutSlider.maxValue = BytesOutMax;
            bytesOutSlider.value = BytesOutAverage;
            bytesOutAverageText.text = TS(BytesOutAverage);
            bytesOutMaxText.text = TS(BytesOutMax);

            bytesIOSlider.maxValue = BytesInAverage + BytesOutAverage;
            bytesIOSlider.value = BytesInAverage;

            var ave = Stats.BytesPerSecondAverage(targetObject);
            if (ave > bytesPerSecondMax)
            {
                bytesPerSecondMax = ave;
            }
            var max = bytesPerSecondMax;
            objectSlider.maxValue = max;
            objectSlider.value = ave;
            objectAverageText.text = TS(ave);
            objectMaxText.text = TS(max);

            allDataText.text =
                "Settled: " + (isNetworkSettled ? $"<color={greenColor}>Yes</color>" : $"<color={redColor}>No</color>") + "\n" +
                "Clogged: " + (isClogged ? $"<color={redColor}>Yes</color>" : $"<color={greenColor}>No</color>") + "\n" +
                $"Throughput%: {ThroughputPercentage:F2}\n" +
                $"RT Variance: {RoundTripVariance:F2}\n" +
                $"Hitches/Tick: {HitchesPerNetworkTick:F2}\n" +
                $"Suffering: {Suffering:F2}\n" +
                $"Time in Room: {TimeInRoom:F2}s\n" +
                "\n" +
                $"Update Interval: {Stats.UpdateInterval(targetObject):F2}s\n" +
                $"Receive Interval: {Stats.ReceiveInterval(targetObject):F2}s\n" +
                $"Final Delay: {Stats.FinalDelay(targetObject):F2}s\n" +
                $"Group: #{Stats.Group(targetObject)}\n" +
                $"Group Delay: {Stats.GroupDelay(targetObject):F2}s\n" +
                "Sleeping: " + (Stats.Sleeping(targetObject) ? "Yes" : "No") + "\n" +
                $"Size: {Stats.Size(targetObject)}\n" +
                $"BPS Average: {Stats.BytesPerSecondAverage(targetObject):F2}\n" +
                $"Total Bytes: {Stats.TotalBytes(targetObject)}\n" +
                $"Reliable Events in Queue: {Stats.ReliableEventsInOutboundQueue(targetObject)}\n" +
                $"Last Send Time: {Stats.LastSendTime(targetObject):F2}s\n" +
                $"Last Receive Time: {Stats.LastReceiveTime(targetObject):F2}s\n";
        }

        private void UpdateDataStorageText()
        {
            var limit = Networking.GetPlayerDataStorageLimit();
            var usage = Networking.GetPlayerDataStorageUsage(local);

            usageSlider.maxValue = limit;
            usageSlider.value = usage;
            usageText.text = TS(usage);
            usageLimitText.text = TS(limit);
        }

        #region Udon Events
        public void UpdateNetworkRequest()
        {
            UpdateNetwork();
            SendCustomEventDelayedSeconds(nameof(UpdateNetworkRequest), updateInterval);
        }

        public override void OnPlayerRestored(VRCPlayerApi player)
        {
            if (player == local)
            {
                UpdateDataStorageText();
            }
        }


        public override void OnPersistenceUsageUpdated()
        {
            UpdateDataStorageText();
        }
        #endregion

        private static string TS(float bytes)
        {
            if (bytes < 1024f)
            {
                return $"{Mathf.RoundToInt(bytes)}";
            }
            else if (bytes < (1024f * 1024f))
            {
                return $"{bytes / 1024f:F2}k";
            }
            else if (bytes < (1024f * 1024f * 1024f))
            {
                return $"{bytes / (1024f * 1024f):F2}m";
            }
            else
            {
                return $"{bytes / (1024f * 1024f * 1024f):F2}g";
            }
        }
    }
}
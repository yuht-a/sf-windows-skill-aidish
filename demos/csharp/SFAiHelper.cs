using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ShifangAI
{
    // ========== 数据模型 ==========

    public class DishInfo
    {
        public string code;
        public string name;
        public double price;
        public string type;
    }

    public class WsRequest
    {
        public int cmd;
        public object data;
    }

    public class WsResponse
    {
        public int cmd;
        public string code;
        public string message;
        public JToken data;
    }

    // ========== SDK 客户端 ==========

    /// <summary>
    /// 食方AI社餐插件 WebSocket SDK 客户端
    /// 使用方式：new SFAiHelper("ws://127.0.0.1:6588", "TEMP_001").Start()
    /// </summary>
    public class SFAiHelper : IDisposable
    {
        // 命令常量
        public const int CMD_ADD_UPDATE    = 100;
        public const int CMD_QUERY_ONE     = 110;
        public const int CMD_QUERY_ALL     = 111;
        public const int CMD_DELETE_ONE    = 120;
        public const int CMD_DELETE_ALL    = 121;
        public const int CMD_RECOG_RESULT  = 200;
        public const int CMD_SET_VISIBLE   = 300;

        // 错误码
        public const string OK       = "00000";
        public const string FAIL     = "00001";
        public const string NOTFOUND = "00400";

        private string _url;
        private string _tempDishCode;
        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
        private bool _disposed;

        // ========== 事件 ==========

        /// <summary>连接成功（含首次和重连）</summary>
        public event Action OnConnected;

        /// <summary>连接断开</summary>
        public event Action<string> OnDisconnected;

        /// <summary>正在重连，参数：第几次重试、等待多少毫秒</summary>
        public event Action<int, int> OnReconnecting;

        /// <summary>重连失败达到上限</summary>
        public event Action OnReconnectFailed;

        /// <summary>收到识别结果（cmd=200），参数为菜品列表</summary>
        public event Action<List<DishInfo>> OnRecognitionResult;

        /// <summary>收到插件响应（非 cmd=200）</summary>
        public event Action<WsResponse> OnResponse;

        public bool IsConnected => _ws?.State == WebSocketState.Open;

        /// <param name="url">WebSocket 地址，默认 ws://127.0.0.1:6588</param>
        /// <param name="tempDishCode">收银软件中临时菜的编码</param>
        public SFAiHelper(string url = "ws://127.0.0.1:6588", string tempDishCode = "TEMP_001")
        {
            _url = url;
            _tempDishCode = tempDishCode;
        }

        // ========== 启动（含自动重连） ==========

        /// <summary>
        /// 启动客户端，后台启动 ReconnectLoop
        /// 自动处理：首次连接、断开重连（指数退避）、消息接收
        /// </summary>
        public void Start()
        {
            _cts = new CancellationTokenSource();
            Task.Run(ReconnectLoop);
        }

        private async Task ReconnectLoop()
        {
            int retry = 0;
            int maxRetry = 10;
            while (!_cts.IsCancellationRequested)
            {
                try
                {
                    _ws = new ClientWebSocket();
                    await _ws.ConnectAsync(new Uri(_url), _cts.Token);
                    retry = 0;                      // 连接成功，重置计数
                    OnConnected?.Invoke();           // 通知外部（首次连接/重连成功）
                    await ReceiveLoop();             // 进入接收循环（阻塞直到断开）
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    OnDisconnected?.Invoke(ex.Message);
                    retry++;
                    if (retry >= maxRetry)
                    {
                        OnReconnectFailed?.Invoke();  // 通知用户检查插件
                        break;
                    }
                    int delayMs = Math.Min(1000 * (int)Math.Pow(2, retry - 1), 30000);
                    OnReconnecting?.Invoke(retry, delayMs);
                    await Task.Delay(delayMs, _cts.Token);
                }
            }
        }

        // ========== 业务接口 ==========

        /// <summary>批量同步菜品（cmd=100），既支持新增也支持更新</summary>
        public async Task SyncDishes(List<DishInfo> dishes)
        {
            await Send(new WsRequest { cmd = CMD_ADD_UPDATE, data = dishes });
        }

        /// <summary>显示插件（cmd=300）</summary>
        public async Task ShowPlugin()
        {
            await Send(new WsRequest { cmd = CMD_SET_VISIBLE, data = new { visible = true } });
        }

        /// <summary>隐藏插件（cmd=300）</summary>
        public async Task HidePlugin()
        {
            await Send(new WsRequest { cmd = CMD_SET_VISIBLE, data = new { visible = false } });
        }

        /// <summary>查询单个菜品（cmd=110）</summary>
        public async Task QueryOneDish(string code)
        {
            await Send(new WsRequest { cmd = CMD_QUERY_ONE, data = new { code } });
        }

        /// <summary>查询所有菜品（cmd=111）</summary>
        public async Task QueryAllDishes()
        {
            await Send(new WsRequest { cmd = CMD_QUERY_ALL });
        }

        /// <summary>删除单个菜品（cmd=120）</summary>
        public async Task DeleteOneDish(string code)
        {
            await Send(new WsRequest { cmd = CMD_DELETE_ONE, data = new { code } });
        }

        /// <summary>删除所有菜品（cmd=121）</summary>
        public async Task DeleteAllDishes()
        {
            await Send(new WsRequest { cmd = CMD_DELETE_ALL });
        }

        // ========== 内部实现 ==========

        private async Task Send(WsRequest req)
        {
            if (_ws?.State != WebSocketState.Open) return;
            string json = JsonConvert.SerializeObject(req);
            byte[] buf = Encoding.UTF8.GetBytes(json);
            await _ws.SendAsync(new ArraySegment<byte>(buf), WebSocketMessageType.Text, true, _cts.Token);
        }

        private async Task ReceiveLoop()
        {
            var buffer = new byte[8192];
            while (_ws.State == WebSocketState.Open)
            {
                var sb = new StringBuilder();
                WebSocketReceiveResult result;
                do
                {
                    result = await _ws.ReceiveAsync(new ArraySegment<byte>(buffer), _cts.Token);
                    sb.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                } while (!result.EndOfMessage);

                HandleMessage(sb.ToString());
            }
        }

        private void HandleMessage(string raw)
        {
            WsResponse resp;
            try { resp = JsonConvert.DeserializeObject<WsResponse>(raw); }
            catch { return; }

            if (resp.cmd == CMD_RECOG_RESULT)
            {
                JArray arr = resp.data as JArray;
                if (arr == null) return;

                var dishes = new List<DishInfo>();
                foreach (var item in arr)
                {
                    dishes.Add(new DishInfo
                    {
                        code = item.Value<string>("code"),
                        name = item.Value<string>("name"),
                        price = item.Value<double>("price"),
                        type = item.Value<string>("type")
                    });
                }
                OnRecognitionResult?.Invoke(dishes);
            }
            else
            {
                OnResponse?.Invoke(resp);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _cts?.Cancel();
            _ws?.Dispose();
        }
    }

    // ========== 使用示例 ==========

    public class UsageExample
    {
        private SFAiHelper _helper;
        private List<DishInfo> _allDishes;
        private string _tempCode = "TEMP_001";

        public void Init()
        {
            _helper = new SFAiHelper("ws://127.0.0.1:6588", _tempCode);

            // 连接成功 → 同步全部菜品
            _helper.OnConnected += async () =>
            {
                _allDishes = GetAllDishesFromDatabase();
                await _helper.SyncDishes(_allDishes);
            };

            // 正在重连
            _helper.OnReconnecting += (retry, delayMs) =>
                Console.WriteLine($"食方插件重连中...第{retry}次，{delayMs}ms后重试");

            // 重连失败
            _helper.OnReconnectFailed += () =>
                System.Windows.Forms.MessageBox.Show("食方插件未启动，请检查！");

            // 核心：接收到识别结果 — 区分临时菜和普通菜
            _helper.OnRecognitionResult += (dishes) =>
            {
                foreach (var dish in dishes)
                {
                    if (dish.code == _tempCode)
                        AddTempDishToCart(dish.name, dish.price);  // 临时菜：用插件价格
                    else
                        AddNormalDishToCart(dish.code);            // 普通菜：用自己价格
                }
            };

            _helper.Start();
        }

        public async void OnStartPayment()  => await _helper.HidePlugin();
        public async void OnPaymentComplete() => await _helper.ShowPlugin();
        public async void OnDishChanged()
        {
            _allDishes = GetAllDishesFromDatabase();
            await _helper.SyncDishes(_allDishes);
        }

        private List<DishInfo> GetAllDishesFromDatabase() => new List<DishInfo>();   // TODO
        private void AddTempDishToCart(string name, double price) { }                 // TODO
        private void AddNormalDishToCart(string code) { }                             // TODO
    }
}

# 第二篇：注意点

## 2.1 自动重连（⚠️ 生产环境必须实现）

### 为什么必须自动重连？

插件可能因以下原因断开 WebSocket 连接：
- 插件程序升级重启
- 收银机网络抖动
- 插件异常崩溃后自动恢复

**如果收银软件不自动重连，将永久丢失识别结果推送（cmd=200），收银系统无法正常使用。**

### 推荐策略：指数退避

```
断开连接
  ↓
第1次重连：等待 1 秒 → 失败 ↓
第2次重连：等待 2 秒 → 失败 ↓
第3次重连：等待 4 秒 → 失败 ↓
第4次重连：等待 8 秒 → 失败 ↓
...
最多重试 10 次，间隔指数递增（上限 30 秒）
  └─ 都失败 → 弹窗通知收银员"食方插件未启动，请检查"
```

### C# 实现

```csharp
// 将 Start() 改为启动一个后台重连循环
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
            OnConnected?.Invoke();           // 通知外部
            await ReceiveLoop();             // 进入接收循环（阻塞直到断开）
        }
        catch (OperationCanceledException) { break; }
        catch (Exception)
        {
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
```

### JavaScript 实现

```javascript
_scheduleReconnect() {
    this.retryCount++;
    if (this.retryCount > this.maxRetry) {
        console.error('食方插件重连失败，已达最大重试次数');
        if (this.onReconnectFailed) this.onReconnectFailed();
        return;
    }
    if (this.onReconnecting) {
        this.onReconnecting(this.retryCount, this.retryDelay);
    }
    setTimeout(() => this._connect(), this.retryDelay);
    this.retryDelay = Math.min(this.retryDelay * 2, this.maxDelay);
}
```

### 重连成功后必须做的事

重连成功后，**务必重新同步一次全部菜品数据**：

```csharp
OnConnected += async () =>
{
    // 重连后立即同步菜品，避免数据不一致
    await SyncDishes(GetAllDishesFromPOS());
};
```

原因：插件重连后，内部数据库可能已经不是最新状态（比如插件重启了），重连时不重新同步会导致识别结果中的菜品信息过期。

---

## 2.2 临时菜处理（⚠️ 核心业务逻辑）

### 什么是临时菜？

临时菜是收银软件中 **价格为 0 元、收银时手动输入价格** 的特殊菜品。例如：当天市场买的时令蔬菜、剩余食材临时搭配。

### 为什么需要特殊处理？

正常的收银流程中，插件只发送菜品编码（code），收银软件按 code 在自己的数据库中查找价格。但临时菜的价格是动态的，插件识别时会给出正确的定价。

### 处理逻辑

```
收到 cmd=200（识别结果）→ 遍历每个菜品：
  │
  ├── dish.code == "你的临时菜编码"（如 "TEMP_001"）
  │   └── 用 dish.price（插件发来的价格）添加到购物车
  │
  └── dish.code == 普通菜
      └── 用收银软件自己的价格，按 code 添加到购物车
```

**注意：普通菜的价格不要用插件发来的，可能已经过时。**

---

## 2.3 显隐控制的时机

| 时机 | 操作 | 注意 |
|------|------|------|
| 收银员点击"支付" | `HidePlugin()` | 必须在支付前隐藏，避免摄像头继续识别干扰 |
| 支付完成 | `ShowPlugin()` | 付款完成后再显示，准备下一轮收银 |
| 收银软件启动 | `ShowPlugin()` | 启动时默认显示 |

**不要在收银进行中随意切换显隐**，否则可能导致正在识别的结果丢失。

---

## 2.4 连接数限制

插件 WebSocket 服务器**只支持一个客户端连接**。如果新的客户端连接，旧的会被自动断开。

因此：
- **一台收银机上只启动一个 WebSocket 客户端实例**
- 不要创建多个 `SFAiHelper` 实例同时连接

---

## 2.5 菜品同步最佳实践

- **首次连接后**：立即调用 `SyncDishes()` 同步全部菜品
- **菜品变更时**：可以调用 `SyncDishes()` 同步全部，也可以只传变更的部分（插件内部做合并）
- **不需要区分新增和更新**：cmd=100 内部会自动判断——存在的更新，不存在的新增
- **code 和 name 必填**：两者都为空时插件会跳过该条
- **价格用途**：插件里的价格仅用于显示参考，实际收银时普通菜以收银软件价格为准

---

## 2.6 关键字段说明

| 字段 | 类型 | 必填 | 说明 |
|------|------|:---:|------|
| `code` | string | ✅ | 菜品在收银软件中的唯一编码，识别结果中用来匹配 |
| `name` | string | ✅ | 菜品名称，用于 code 匹配失败时的兜底查找 |
| `price` | double | ❌ | 菜品价格，仅作为参考（普通菜用收银软件自己的价格） |
| `type` | string | ❌ | 菜品分类（如"热菜""凉菜""主食"），用于插件内分组显示 |

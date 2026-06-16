# 食方AI社餐插件 SDK

[![C#](https://img.shields.io/badge/C%23-SDK-brightgreen)](demos/csharp/SFAiHelper.cs)
[![JavaScript](https://img.shields.io/badge/JavaScript-SDK-yellow)](demos/javascript/SFAiHelper.js)
[![HTTP](https://img.shields.io/badge/HTTP-API-blue)](demos/http/SFAiHttpClient.cs)

食方AI社餐插件 SDK —— 帮助收银软件快速接入AI菜品识别。

## 快速开始

```csharp
var helper = new SFAiHelper("ws://127.0.0.1:6588", "TEMP_001");

// 连接成功 → 同步菜品
helper.OnConnected += async () => {
    await helper.SyncDishes(GetAllDishes());
};

// 听识别结果 → 临时菜用插件price，普通菜用自己price
helper.OnRecognitionResult += (dishes) => {
    foreach (var d in dishes) {
        if (d.code == "TEMP_001")
            AddTempDish(d.name, d.price);
        else
            AddNormalDish(d.code);
    }
};

helper.Start();  // 启动（含自动重连）
```

## 文档

| 文档 | 链接 |
|------|------|
| 主文档 | [SKILL.md](SKILL.md) |
| 原理篇 | [guides/getting-started.md](guides/getting-started.md) |
| 注意点 | [guides/important-notes.md](guides/important-notes.md) |
| API参考 | [references/api-reference.md](references/api-reference.md) |
| 检查清单 | [guides/checklist.md](guides/checklist.md) |
| FAQ | [references/faq.md](references/faq.md) |

## Demo 代码

| 语言 | 文件 |
|------|------|
| C# (WebSocket) | [demos/csharp/SFAiHelper.cs](demos/csharp/SFAiHelper.cs) |
| JavaScript (WebSocket) | [demos/javascript/SFAiHelper.js](demos/javascript/SFAiHelper.js) |
| C# (HTTP) | [demos/http/SFAiHttpClient.cs](demos/http/SFAiHttpClient.cs) |

## 端口

| 服务 | 端口 | 协议 |
|------|------|------|
| WebSocket Server | 6588 | WebSocket (推荐) |
| HTTP Server | 6567 | REST API |

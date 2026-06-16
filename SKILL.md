---
name: "sf-ai-dish-sdk-integration"
description: "食方AI社餐插件SDK对接技能。当收银软件开发者需要接入食方AI菜品识别插件、了解WebSocket/HTTP API接口、同步菜品数据、接收识别结果、处理临时菜、管理插件显隐时调用此技能。覆盖面包括C#、JavaScript和HTTP三种对接方式的完整Demo。"
---

# 食方AI社餐插件 SDK 对接指南

> **快速导航：** [原理篇](guides/getting-started.md) | [注意点](guides/important-notes.md) | [API参考](references/api-reference.md) | [C# Demo](demos/csharp/SFAiHelper.cs) | [JS Demo](demos/javascript/SFAiHelper.js) | [HTTP Demo](demos/http/SFAiHttpClient.cs) | [检查清单](guides/checklist.md) | [FAQ](references/faq.md)

## 概述

食方AI社餐插件通过AI摄像头自动识别菜品，将识别结果发送给收银软件。收银软件通过 **WebSocket（推荐）** 或 HTTP 与插件通信。

## 快速开始（3分钟）

```
1. 连接 ws://127.0.0.1:6588
2. 启动时 SyncDishes(全部菜品) → 插件就能识别了
3. 监听 OnRecognitionResult → 处理临时菜/普通菜加到购物车
4. 支付时 HidePlugin() / 支付完 ShowPlugin() → 循环
```

## 两种对接方式

| | WebSocket（推荐） | HTTP |
|---|---|---|
| **地址** | `ws://127.0.0.1:6588` | `http://127.0.0.1:6567` |
| **接收识别结果** | ✅ cmd=200 主动推送 | ❌ 不支持 |
| **适用场景** | 正式使用 | 仅测试 |

## 命令一览

| cmd | 功能 | 方向 |
|-----|------|------|
| 100 | 批量增/改菜品 | → 插件 |
| 110 | 查询单个菜品 | → 插件 |
| 111 | 查询所有菜品 | → 插件 |
| 120 | 删除单个菜品 | → 插件 |
| 121 | 删除所有菜品 | → 插件 |
| 200 | **识别结果推送** | ← 插件 |
| 300 | 显示/隐藏插件 | → 插件 |

## 对接检查清单（核心）

- [ ] `Start()` 后 OnConnected 触发
- [ ] OnConnected 中立即 SyncDishes(全部菜品)
- [ ] OnRecognitionResult 中正确区分临时菜（用插件price）vs 普通菜（用自己price）
- [ ] 实现了指数退避自动重连（很重要！）
- [ ] 重连成功后重新 SyncDishes()
- [ ] 支付时 HidePlugin() / 支付完 ShowPlugin()

## 详细文档

| 文档 | 内容 |
|------|------|
| [原理篇](guides/getting-started.md) | 架构图、匹配策略、完整流程图 |
| [注意点](guides/important-notes.md) | 自动重连、临时菜、显隐时机、同步最佳实践 |
| [API参考](references/api-reference.md) | 全部7个cmd的请求/响应格式 |
| [检查清单](guides/checklist.md) | 20+项逐条检查 |
| [FAQ](references/faq.md) | 常见问题及解答 |

## Demo 代码

| 语言 | 文件 | 特点 |
|------|------|------|
| C# | [SFAiHelper.cs](demos/csharp/SFAiHelper.cs) | 完整类、自动重连、7个业务接口 |
| JavaScript | [SFAiHelper.js](demos/javascript/SFAiHelper.js) | 完整类、指数退避重连、浏览器端 |
| HTTP(C#) | [SFAiHttpClient.cs](demos/http/SFAiHttpClient.cs) | HTTP客户端（无法接收识别结果） |

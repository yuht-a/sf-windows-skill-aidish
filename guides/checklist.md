# 对接检查清单

## 环境准备
- [ ] 收银机已安装食方AI菜品识别专用摄像头及驱动
- [ ] 食方AI社餐插件程序已安装并激活
- [ ] 插件进程正在运行（任务管理器中可见）

## WebSocket 对接
- [ ] `SFAiHelper` 类已集成到收银软件项目中
- [ ] `Start()` 后 `OnConnected` 被触发（说明连接成功）
- [ ] 连接成功后立即调用了 `SyncDishes()` 同步全部菜品
- [ ] `OnRecognitionResult` 回调中正确区分了临时菜和普通菜
- [ ] 普通菜用收银软件自己的价格加入购物车
- [ ] 临时菜用插件发来的 `price` 加入购物车

## 自动重连
- [ ] `ReconnectLoop` 已实现指数退避重连（1s→2s→4s→...→30s上限）
- [ ] `OnReconnecting` 触发时不会阻塞收银主流程
- [ ] `OnReconnectFailed` 触发时弹窗通知了收银员
- [ ] 重连成功后在 `OnConnected` 中重新调用了 `SyncDishes()`

## 显隐控制
- [ ] 收银员点"支付"时调用了 `HidePlugin()`
- [ ] 支付完成后调用了 `ShowPlugin()`
- [ ] 不会在收银过程中随意切换显隐

## HTTP 接口（可选）
- [ ] 菜品增删改查接口可正常调用（用于测试或非识别场景）
- [ ] POST `/api/v1/products` 批量新增/修改 √
- [ ] GET `/api/v1/products/{code}` 查询单个 √
- [ ] GET `/api/v1/products` 查询全部 √
- [ ] DELETE `/api/v1/products/{code}` 删除单个 √
- [ ] DELETE `/api/v1/products/clear` 删除全部 √

## 端到端测试
- [ ] 在插件界面中能看到同步过去的菜品列表
- [ ] 选中一个菜品 → 点"学习" → 放对应菜到摄像头下
- [ ] 插件自动识别 → 收银员确认 → 收银软件购物车正确添加了该菜品
- [ ] 临时菜场景：学习一个临时菜 → 识别 → 购物车中临时菜的价格与插件显示一致
- [ ] 断开连接 → 自动重连成功 → 继续正常使用

## 程序退出
- [ ] 收银软件退出时调用了 `Dispose()` 或 `Stop()` 断开 WebSocket
- [ ] 不会导致未处理的异常或崩溃

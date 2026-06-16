# WebSocket API 接口参考

## 通用格式

**请求：**
```json
{"cmd": int, "data": obj/arr}
```

**响应：**
```json
{"cmd": int, "code": "00000", "message": "success", "data": xxx}
```

**错误码：**

| code | 含义 |
|------|------|
| `"00000"` | 成功 |
| `"00001"` | 失败 |
| `"00400"` | 未找到 |

---

## cmd=100 — 批量增加/更新菜品

插件内部会按 `code → name` 两级匹配：存在的更新，不存在的新增。

**请求：**
```json
{
  "cmd": 100,
  "data": [
    {
      "code": "菜品编码(string, 必填)",
      "name": "菜品名称(string, 必填)",
      "price": 10.5,
      "type": "菜品类别(string, 可选)"
    }
  ]
}
```

**响应：**
```json
{"cmd": 100, "code": "00000", "message": "success", "data": ""}
```

---

## cmd=110 — 查询单个菜品

**请求：**
```json
{"cmd": 110, "data": {"code": "菜品编码"}}
```

**响应（找到）：**
```json
{
  "cmd": 110, "code": "00000", "message": "success",
  "data": {"code": "xxx", "name": "xxx", "price": 10.5, "type": "类别"}
}
```

**响应（未找到）：**
```json
{"cmd": 110, "code": "00400", "message": "not found", "data": ""}
```

---

## cmd=111 — 查询所有菜品

**请求：**
```json
{"cmd": 111}
```

**响应：**
```json
{
  "cmd": 111, "code": "00000", "message": "success",
  "data": [
    {"code": "001", "name": "红烧肉", "price": 28.0, "type": "热菜"},
    {"code": "002", "name": "西红柿炒蛋", "price": 16.0, "type": "热菜"}
  ]
}
```

---

## cmd=120 — 删除单个菜品

**请求：**
```json
{"cmd": 120, "data": {"code": "菜品编码"}}
```

**响应：**
```json
{"cmd": 120, "code": "00000", "message": "success", "data": ""}
```

---

## cmd=121 — 删除所有菜品

**请求：**
```json
{"cmd": 121}
```

**响应：**
```json
{"cmd": 121, "code": "00000", "message": "success", "data": ""}
```

---

## cmd=200 — 识别结果推送（插件 → 收银软件）

当收银员在插件中点击"确认"后，插件主动推送。**这是整个方案的核心消息，必须正确处理。**

```json
{
  "cmd": 200, "code": "00000", "message": "success",
  "data": [
    {
      "code": "菜品编码",
      "name": "菜品名称",
      "price": 10.5,
      "type": "类别"
    }
  ]
}
```

**处理逻辑：**
```
遍历 data[]:
  ├── code 是临时菜 → 用插件发来的 price 添加到购物车
  └── code 是普通菜 → 用收银软件自己的价格，按 code 正常添加
```

---

## cmd=300 — 显示/隐藏插件

**显示：**
```json
{"cmd": 300, "data": {"visible": true}}
```

**隐藏：**
```json
{"cmd": 300, "data": {"visible": false}}
```

**响应：**
```json
{"cmd": 300, "code": "00000", "message": "success", "data": ""}
```

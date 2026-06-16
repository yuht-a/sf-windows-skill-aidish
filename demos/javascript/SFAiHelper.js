/**
 * 食方AI社餐插件 WebSocket SDK 客户端（浏览器端）
 *
 * 使用方式：
 *   const helper = new SFAiHelper('ws://127.0.0.1:6588', 'TEMP_001');
 *   helper.onRecognitionResult = (dishes) => { ... };
 *   helper.start();
 */

class SFAiHelper {
    /**
     * @param {string} url - WebSocket 地址，默认 ws://127.0.0.1:6588
     * @param {string} tempDishCode - 收银软件中临时菜的编码
     */
    constructor(url = 'ws://127.0.0.1:6588', tempDishCode = 'TEMP_001') {
        this.url = url;
        this.tempDishCode = tempDishCode;
        this.ws = null;
        this.retryCount = 0;
        this.maxRetry = 10;
        this.retryDelay = 1000;
        this.maxDelay = 30000;

        // 回调函数
        this.onConnected = null;                              // function()
        this.onDisconnected = null;                           // function(reason)
        this.onReconnecting = null;                           // function(retryNum, delayMs)
        this.onReconnectFailed = null;                        // function()
        this.onRecognitionResult = null;                      // function(dishes[])
        this.onResponse = null;                               // function(resp)
    }

    // ========== 启动连接（含自动重连） ==========

    start() {
        this._connect();
    }

    _connect() {
        this.ws = new WebSocket(this.url);

        this.ws.onopen = () => {
            this.retryCount = 0;
            this.retryDelay = 1000;
            console.log('食方插件已连接');
            if (this.onConnected) this.onConnected();
        };

        this.ws.onclose = (event) => {
            console.log('食方插件连接断开:', event.reason);
            if (this.onDisconnected) this.onDisconnected(event.reason);
            this._scheduleReconnect();
        };

        this.ws.onerror = (error) => {
            console.error('WebSocket error:', error);
        };

        this.ws.onmessage = (event) => {
            this._handleMessage(event.data);
        };
    }

    /** 指数退避重连：1s → 2s → 4s → ... → 30s上限，最多10次 */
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
        console.log(`食方插件将在 ${this.retryDelay}ms 后重连（第${this.retryCount}次）`);
        setTimeout(() => this._connect(), this.retryDelay);
        this.retryDelay = Math.min(this.retryDelay * 2, this.maxDelay);
    }

    // ========== 业务接口 ==========

    _send(cmd, data) {
        if (this.ws && this.ws.readyState === WebSocket.OPEN) {
            this.ws.send(JSON.stringify({ cmd, data }));
        }
    }

    /** cmd=100 批量同步菜品 */
    syncDishes(dishes) { this._send(100, dishes); }

    /** cmd=110 查询单个菜品 */
    queryOneDish(code) { this._send(110, { code }); }

    /** cmd=111 查询所有菜品 */
    queryAllDishes() { this._send(111); }

    /** cmd=120 删除单个菜品 */
    deleteOneDish(code) { this._send(120, { code }); }

    /** cmd=121 删除所有菜品 */
    deleteAllDishes() { this._send(121); }

    /** cmd=300 显示插件 */
    showPlugin() { this._send(300, { visible: true }); }

    /** cmd=300 隐藏插件 */
    hidePlugin() { this._send(300, { visible: false }); }

    stop() {
        if (this.ws) { this.ws.close(); this.ws = null; }
    }

    // ========== 内部消息处理 ==========

    _handleMessage(raw) {
        let resp;
        try { resp = JSON.parse(raw); } catch(e) { return; }

        if (resp.cmd === 200) {
            if (this.onRecognitionResult) {
                this.onRecognitionResult(resp.data || []);
            }
        } else if (this.onResponse) {
            this.onResponse(resp);
        }
    }
}

// ========== 使用示例 ==========
if (typeof window !== 'undefined') {
    window.SFAiHelper = SFAiHelper;
}

/*
const helper = new SFAiHelper('ws://127.0.0.1:6588', 'TEMP_001');

helper.onConnected = () => {
    const dishes = getAllDishesFromDatabase(); // TODO: 从数据库读取
    helper.syncDishes(dishes);
};

helper.onReconnecting = (retry, delayMs) => {
    console.log(`食方插件重连中...第${retry}次，${delayMs}ms后重试`);
};

helper.onReconnectFailed = () => {
    alert('食方插件未启动，请检查！');
};

// 核心：收到识别结果 — 区分临时菜和普通菜
helper.onRecognitionResult = (dishes) => {
    dishes.forEach(dish => {
        if (dish.code === helper.tempDishCode) {
            addTempDishToCart(dish.name, dish.price);  // 临时菜：用插件价格
        } else {
            addNormalDishToCart(dish.code);            // 普通菜：用自己价格
        }
    });
};

helper.start();

// 收银流程：
// 支付时   → helper.hidePlugin()
// 支付完成 → helper.showPlugin()
// 菜品变更 → helper.syncDishes(getAllDishesFromDatabase())
*/

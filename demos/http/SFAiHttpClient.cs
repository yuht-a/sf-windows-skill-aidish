using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json;

/// <summary>
/// 食方AI社餐插件 HTTP 客户端
/// 仅用于菜品管理，无法接收识别结果（cmd=200）。建议使用 WebSocket 方式。
/// </summary>
public class SFAiHttpClient
{
    private HttpClient _http;
    private string _baseUrl;

    public SFAiHttpClient(string baseUrl = "http://127.0.0.1:6567")
    {
        _baseUrl = baseUrl;
        _http = new HttpClient();
    }

    /// <summary>POST /api/v1/products — 批量新增/修改菜品</summary>
    public async Task SyncDishes(List<DishInfo> dishes)
    {
        var json = JsonConvert.SerializeObject(dishes);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var resp = await _http.PostAsync($"{_baseUrl}/api/v1/products", content);
        resp.EnsureSuccessStatusCode();
    }

    /// <summary>GET /api/v1/products/{code} — 查询单个菜品</summary>
    public async Task<DishInfo> GetDish(string code)
    {
        var resp = await _http.GetAsync($"{_baseUrl}/api/v1/products/{code}");
        var json = await resp.Content.ReadAsStringAsync();
        return JsonConvert.DeserializeObject<DishInfo>(json);
    }

    /// <summary>GET /api/v1/products — 查询所有菜品</summary>
    public async Task<List<DishInfo>> GetAllDishes()
    {
        var resp = await _http.GetAsync($"{_baseUrl}/api/v1/products");
        var json = await resp.Content.ReadAsStringAsync();
        return JsonConvert.DeserializeObject<List<DishInfo>>(json);
    }

    /// <summary>DELETE /api/v1/products/{code} — 删除单个菜品</summary>
    public async Task DeleteDish(string code)
    {
        await _http.DeleteAsync($"{_baseUrl}/api/v1/products/{code}");
    }

    /// <summary>DELETE /api/v1/products/clear — 删除所有菜品</summary>
    public async Task ClearAllDishes()
    {
        await _http.DeleteAsync($"{_baseUrl}/api/v1/products/clear");
    }

    /// <summary>POST /api/v1/ui/show — 显示插件</summary>
    public async Task ShowPlugin()
    {
        await _http.PostAsync($"{_baseUrl}/api/v1/ui/show", null);
    }

    /// <summary>POST /api/v1/ui/hide — 隐藏插件</summary>
    public async Task HidePlugin()
    {
        await _http.PostAsync($"{_baseUrl}/api/v1/ui/hide", null);
    }
}

public class DishInfo
{
    public string code;
    public string name;
    public double price;
    public string type;
}

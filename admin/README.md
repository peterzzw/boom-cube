# Boom Cube Analytics Admin

内部数据分析后台。只调用现有 Node API，不写死数字，不 Mock。

## 启动

```bash
cd admin
npm install
npm run dev
```

浏览器打开：

```
http://127.0.0.1:5173
```

## API 地址

复制 `.env.example` 为 `.env`：

```
VITE_API_BASE_URL=http://112.124.6.253
```

如果 API 跑在本机：

```
VITE_API_BASE_URL=http://127.0.0.1:8787
```

## 生产地址

```
http://112.124.6.253/admin/
```

生产构建走同源 `/api`，不写死公网 IP。

```bash
cd admin
npm run build
```

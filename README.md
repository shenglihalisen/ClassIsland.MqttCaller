# MQTT 喊人 / MQTT Caller

通过 MQTT 接收喊人消息，在 ClassIsland 主浮窗下方弹出同风格通知窗口并朗读。适用于校园找人、教师通知等场景。
Receives "call someone" messages over MQTT, shows a styled notification below ClassIsland's floating window, and speaks the text aloud.

---

## 功能 / Features

- 弹窗贴在 ClassIsland 浮窗下方，不遮挡全屏 / Popup anchored below the main floating window
- 最多同时显示 5 条，新消息向上堆叠，旧的自动上移 / Up to 5 stacked popups; older cards slide up
- Windows SAPI 语音朗读，支持按消息指定次数 / Speech via Windows SAPI, per-message repeat count
- ClassIsland 风格倒计时条，读完或倒计时结束自动消失 / Styled countdown bar, auto-close after speech or timeout
- 本地存档：收到的每条消息写入 JSONL，最多保留 500 条 / Local JSONL archive of received messages (last 500)
- 回执机制：发送端可显示「已送达」/ Delivery receipt so senders know the message arrived
- 设置页可调：不透明度、圆角、展示时长、长文本滚动、开机自启 / Settings for opacity, radius, duration, marquee, autostart
- 凭据只存在插件配置目录，不写死在包内 / Credentials stay in the plugin config folder, never baked in

---

## 一、MQTT 快速上手 / Quick Start

### 1. 准备 MQTT 服务器 / Prepare an MQTT broker

任何标准 MQTT broker 都能用。下面以 MixIO（国内免费、无需自建）为例：
Any standard MQTT broker works. Example using MixIO (free, no self-hosting):

| 配置项 / Field | 值 / Value |
|---|---|
| 服务器 / Broker | `mixio.mixly.cn` |
| TCP 端口 / TCP port | `1883` |
| WebSocket 端口 / WebSocket port | `8084` |
| 账号 / Username | `<你的账号>` / `<your username>` |
| 密钥 / Password | `<你的连接密钥>` / `<your password>` |
| 项目名 / Project | `<你的项目名>` / `<your project>` |

> 账号、密钥、项目名请替换成你自己的，不要使用示例中的占位符。
> Replace the placeholders with your own credentials.

### 2. 插件里填什么 / What to enter in the plugin

打开【应用设置】→【MQTT 喊人】，填写：
Open [App Settings] → [MQTT Caller] and fill in:

| 设置项 / Setting | 说明 / Description |
|---|---|
| 服务器 / Broker | `mixio.mixly.cn` |
| 端口 / Port | `1883`（插件是桌面程序，用 TCP 即可）/ use `1883` for the desktop plugin |
| TLS | 一般不勾 / usually off |
| 账号 / Username | 你的 MQTT 账号 / your MQTT username |
| 密码 / Password | 你的连接密钥 / your password |
| 项目名 / Project | 你在平台创建的项目名 / your project name |
| 主题 / Topic | 默认 `call`，可改成 `notice`、`喊话` 等 / defaults to `call` |

点「保存并重连」，状态显示「已连接」即成功。
Click [Save & Reconnect]; "Connected" means it is ready.

### 3. 端口怎么选 / Which port to use

| 场景 / Scenario | 协议 / Protocol | 端口 / Port |
|---|---|---|
| 本插件（Windows 桌面） / This plugin | TCP | 1883 |
| 网页版本地双击打开 / Web page via file:// | WebSocket over TLS | 8084 |
| 手机 APP / Android app | WebSocket over TLS | 8084 |

原因：浏览器把本地文件页面视为安全上下文，会拦截非加密的 `ws://`，因此网页版必须走加密端口 8084。桌面程序不受此限制。
Browsers treat `file://` pages as secure contexts and block plain `ws://`, so the web page must use the encrypted port 8084. Desktop apps are not restricted.

### 4. 主题规则 / Topic rules

完整主题由三部分自动拼接：
The full topic is composed from three parts:

```
<账号>/<项目名>/<主题>
<username>/<project>/<topic>
```

例如账号 `alice`、项目 `school`、主题 `call`：
Example — username `alice`, project `school`, topic `call`:

```
发送主题 / Publish topic:  alice/school/call
回执主题 / Receipt topic:  alice/school/call_ack
```

回执主题是在发送主题后加 `_ack`，插件会自动订阅，无需手动填写。
The receipt topic is the publish topic plus `_ack`; the plugin subscribes to it automatically.

### 5. 发送消息 / Publish a message

推荐 JSON 格式：
Recommended JSON payload:

```json
{
  "content": "请张三到语文老师办公室",
  "speech": true,
  "repeat": 2
}
```

| 字段 / Field | 类型 / Type | 默认 / Default | 说明 / Description |
|---|---|---|---|
| `content` | string | 必填 / required | 显示与朗读的文本 / text to display and speak |
| `speech` | bool | `true` | 是否朗读 / whether to speak aloud |
| `repeat` | int | `1` | 朗读次数（1–10）/ repetitions (1–10) |

也兼容纯文本：整句显示并朗读 1 次。
Plain text is also accepted: displayed and spoken once.

用 MQTT 客户端发送示例（以 `mosquitto_pub` 为例）：
Example with `mosquitto_pub`:

```bash
mosquitto_pub -h mixio.mixly.cn -p 1883 \
  -u "<你的账号>" -P "<你的连接密钥>" \
  -t "<你的账号>/<你的项目名>/call" \
  -m '{"content":"请张三到语文老师办公室","speech":true,"repeat":2}'
```

### 6. 回执 / Delivery receipt

接收端成功收到消息后，会向 `<发送主题>_ack` 回一条 JSON：
After receiving a message, the plugin publishes a JSON receipt to `<topic>_ack`:

```json
{"status": "acked", "content": "请张三到语文老师办公室", "by": "<接收端电脑名>"}
```

发送端（网页 / 安卓 / 独立版）订阅这个主题后就能显示「✓ 已送达 电脑名」。
Senders that subscribe to this topic can show "✓ Delivered".

---

## 二、发送端怎么配 / Sender setup

三个发送端使用同一套 MQTT 配置，**服务器、账号、密钥、项目名、主题必须完全一致**，否则收不到：
All three senders use the same configuration — broker, username, password, project and topic must match exactly:

| 发送端 / Sender | 形态 / Form | 说明 / Note |
|---|---|---|
| 网页版 / Web | `index.html`，浏览器双击打开 / double-click | 本地打开自动走 8084 加密端口；Safari 不支持本地联网，请用 Chrome/Edge / uses port 8084 automatically; Safari blocks local file networking, use Chrome/Edge |
| 安卓版 / Android | `.apk` | 手机安装后填同样的配置 / install and enter the same settings |
| 独立版 / Standalone | Windows / macOS 桌面程序 | 可设开机自启，也能查看接收记录 / supports autostart and local archive |

---

## 三、本地存档 / Local archive

收到的消息会写入本地 JSONL 文件，保留最近 500 条，避免平台侧数据丢失：
Received messages are archived locally as JSONL (last 500 entries):

```
%LocalAppData%\MqttCaller\received.jsonl   (Windows)
~/Library/Application Support/MqttCaller/received.jsonl   (macOS)
```

在插件设置页底部可以查看最近 20 条。
The settings page shows the 20 most recent entries.

---

## 四、故障排查 / Troubleshooting

| 现象 / Symptom | 原因与处理 / Cause and fix |
|---|---|
| 状态一直「连接中」 / Stuck connecting | 检查服务器、端口、账号密码；确认 broker 可达 / check broker, port and credentials |
| 显示「已连接」但没弹窗 / Connected but no popup | 主题不一致；确认发送端和接收端的项目名、主题相同 / topic mismatch between sender and receiver |
| 声音不响 / No audio | 确认系统音量，或消息里 `speech` 为 `true` / check system volume and the `speech` flag |
| 网页版连不上 / Web page cannot connect | 换 Chrome/Edge；不要用 Safari 打开本地文件 / use Chrome/Edge, not Safari for local files |
| 文字抖动 / Text jitter | 升级到 1.2.0.0 或更新版本，已修复 / fixed in 1.2.0.0 and later |
| 接收端多个同时运行 / Multiple receivers running | 一条消息会弹多次窗、回多条回执；只保留一个 / only one receiver should run at a time |

---

## 隐私说明 / Privacy

账号、密钥只保存在本机插件配置目录，不随插件包分发，也不会上传到第三方。
Credentials are stored only in the local plugin config folder; they are never bundled or uploaded.

MIT License.

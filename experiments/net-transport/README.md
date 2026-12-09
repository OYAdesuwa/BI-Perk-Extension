# BI-Net-Experiment（传输实验，不是正式功能）

用于验证“修改版主机能否通过原生可靠广播，把一小段测试数据送到同版本客户端，而不在聊天框产生多余文字”。

## 安装（主机与客机都要）

1. 关闭游戏；
2. 把 `js/main.js` 放到：
   `...\Deep Rock Galactic\FSD\Binaries\Win64\ue4ss\mods\BI-Net-Experiment\js\main.js`
3. 双方重启游戏。

需要双方已有 UE4SSL JavaScript 运行时。本实验不改原 Build Inspector、原 PAK、存档或装备。

## 测试

1. 朋友当主机，你当客机，进入同一任务；
2. 主机按一次 **F9**；客机不要按；
3. 双方检查聊天框是否出现 `BIP1|TEST` 或其他异常文字；
4. 主机日志：`ue4ss\UE4SS.log` 搜索 `[BI-NET-TEST] sending one test packet`；
5. 客机日志：搜索 `[BI-NET-TEST] TEST PACKET RECEIVED`。

## 判定

- 客机收到且双方聊天框无异常：传输通道可作为后续快照同步候选；
- 客机收到但出现文字：通道可用但不可直接发布，需要更换封包方式；
- 客机没收到：放弃该通道，转正式复制 Actor 路线。

默认不自动广播；只有主机按 F9 才发送一条测试消息。不要在公共房间测试。

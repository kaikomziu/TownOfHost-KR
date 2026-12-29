# TownOfHost-KR(TownOfHost 非公式フォーク)

> [!IMPORTANT]
> **TownOfHost-KR は [TownOfHost](https://github.com/tukasa0001/TownOfHost)(TOH)の非公式フォークです。**
> - フォーク元: https://github.com/tukasa0001/TownOfHost(5.1.14)
> - TOH の開発者、Innersloth、移植元の TownOfHost-Pko / SuperNewRoles の開発者とは関係ありません。
> - このフォークの不具合を、TOH や TOH-Pko などに報告しないでください。かるわかに伝えてください。
> - 制作: かるわか。このフォークは **AI(Claude Code)で作成** しました。
> - ライセンス: GPL-3.0([LICENSE](./LICENSE))

この Mod は非公式のもので、Among Us の開発元である Innersloth は一切関与していません。問題があっても公式に問い合わせないでください。

> [!WARNING]
> 2.0.0 は**予備版**です。ビルドは通っていますが、**ゲーム内の動作はまだ確認していません**。

## 対応バージョン

- Among Us **2026.9.29(v19・64bit)** 以降
- TownOfHost-KR **2.0.0**

ホストが導入すれば動きます(参加者は Mod なしでも参加できる作りです。TownOfHost-KR では未確認)。

## 守ってほしいこと

- 公開ルームは「MOD限定公開」で作った部屋だけです。自分でビルドして配布していない版(非公開フォーク)では、本家のフォークガイドラインにより公開ルームを建てられません。
- ゲームを始める前に、参加者へ「TownOfHost の非公式フォークを使っている」ことを伝えてください(入室時のお知らせにも出ます)。
- [Among Us Mod Policy](https://www.innersloth.com/among-us-mod-policy/) に従ってください。

## 本家 TOH と違うところ

- 名前は TownOfHost-KR、色は `#ff8c00`
- 公開ルームは MOD 限定のみ、Discord ボタンなし、自動アップデート無効
- ForkId は `TownOfHost-KR`、GUID は `com.karuwaka.townofhost-kr`
- 設定などの保存先は `TOHKR_DATA` フォルダ(本家の `TOH_DATA` とは別)
- v19 の新役職 Judge / SpiritGuide は未対応のため無効
- アサインモードに「人数指定」を追加。役職の人数を「最小・最大」ではなく 1 つの数で決めます。インポスター役職の合計は、バニラ設定のインポスター人数と同じにします
- `/cmd` でコマンド一覧を表示
- 入室時とロビーに戻ったときのお知らせ
- 設定「自動でペットを付与する」(初期値オン)。ペットを撫でて能力を使う役職にペットが無いとき、自動で付けます
- 追加役職 21 個(下の表)

本家と同じ機能・役職・コマンド・ホットキーは [TOH の README](https://github.com/tukasa0001/TownOfHost#readme) を見てください。テンプレートなどのファイルの場所は `TOH_DATA` を `TOHKR_DATA` と読み替えてください。

## 画面

ゲーム内での見た目と操作は未確認です。

- ロビーの設定メニューで「TOH 設定」を押すと専用の画面が開きます。左で分類、中央で役職を選び、右の「<」「>」で値を変えます(Shift を押しながらで 5 ずつ)。一覧はマウスホイールで送ります
- タイトル画面は TownOfHost-KR のロゴにしています
- 画面の構成は SuperNewRoles を参考にしました。画像とコードは新しく作ったものです

## MOD限定公開

ゲーム内の動作は未確認です。

- 設定 → 全般 → MOD の設定ボタンの中の「MOD限定公開」を ON にしてから部屋を作ります(初期値は OFF)
- ON で作った部屋は、TownOfHost-KR で ON にしている人の検索にだけ出ます。MOD の無い人は、部屋コードでも入れません。参加する人も全員この MOD を入れて ON にします
- ON の間は、MOD の無い部屋には入れない可能性があります。ふだんの部屋で遊ぶときは OFF にします
- OFF のときは今まで通りです(非公開ルームのみ。MOD の無い人もコードで入れます)
- 切り替えは部屋を作る前に行います。作った後に切り替えても、その部屋は変わりません
- Among Us 公式の MOD 登録([AmongUsModdingInformation](https://github.com/Innersloth-LLC/AmongUsModdingInformation))を使っています

## 役職一覧ページ

`site/index.html` をブラウザで開くと、全役職と効果を検索・陣営ごとに確認できます。Web 版は https://kaikomziu.github.io/TownOfHost-KR/ です。役職や説明を変えたら `python site/build.py` で作り直します。

## 追加役職

秒数などはすべて初期値で、設定で変えられます。キルできる役職のキルクールは、特に書かなければ 30 秒です。出典が「P-P」の役職は、かるわかの前のフォーク Town Of Host-P-P で作ったものです。

### インポスター

| 役職 | 能力 | 主な初期値 | 出典 |
| --- | --- | --- | --- |
| 潜伏者 | ベントに潜っている間、キルクールが速く進む | 進行 3 倍 | P-P |
| 口止め屋 | シェイプシフトボタンで選んだ人の、次の会議の投票を 0 票にする | 2 回、クールダウン 20 秒、全員に公表 | P-P |
| イビルボタナー | ファントムボタンで、どこからでも緊急会議を開く | 1 回、クールダウン 20 秒 | P-P |
| ハイエナ | 死体の近くにいる間、キルクールが速く進む | 進行 3 倍、距離 2 | P-P |
| 足止め屋 | シェイプシフトボタンで選んだ人を、数秒動けなくする | 3 秒、クールダウン 25 秒 | P-P |
| イビルサイエンティスト | ファントムの「消える」で一定時間透明になる | 10 秒、クールダウン 30 秒 | SuperNewRoles |
| 孤狼 | 周りに誰もいないとキルクールが速く進み、2 人以上いると止まる | 進行 2 倍、距離 3 | P-P |

### マッドメイト

| 役職 | 能力 | 主な初期値 | 出典 |
| --- | --- | --- | --- |
| マッドスター | 能力なし。全員から名前が黄色く見える。インポスター陣営と一緒に勝利 | - | P-P |

### クルーメイト

| 役職 | 能力 | 主な初期値 | 出典 |
| --- | --- | --- | --- |
| スター | 能力なし。全員から名前が黄色く見える | - | SuperNewRoles |
| 目撃者 | 近くでキルが起きると、次の会議でキラーの色が明るいか暗いかが分かる | 距離 3、被害者の名前も分かる | P-P |
| カメラマン | ペットを撫でて近くの人を撮影し、次の会議で公開する | 3 回、クールダウン 15 秒、全員に公開 | P-P |
| ナイスボタナー | ペットを撫でて、どこからでも緊急会議を開く | 1 回、クールダウン 20 秒 | P-P |
| 記録係 | 会議の最初に、前のターンで死んだ順番が分かる | - | P-P |
| 救急隊員 | 自分で通報すると、死後何秒かが幅で分かる | 幅 5 秒 | P-P |
| ナイスサイエンティスト(試作) | ファントムの「消える」で一定時間透明になる。キル・ベント・サボタージュは不可。タスクなし | 10 秒、クールダウン 30 秒 | SuperNewRoles |
| 灯台守 | ペットを撫でると、近くにいた全員の視界が一時的に広がる | 5 秒、2 倍、距離 3、クールダウン 20 秒 | P-P |
| 万歩計 | 会議の最初に、前のターンで一番歩いた人と一番動かなかった人が分かる | 両方分かる | P-P |
| 逆探知 | サボタージュが起きた瞬間、起こした人がいた部屋が分かる(ドア閉めは対象外) | 3 回、1 ターン目から | P-P |

### 第三陣営

| 役職 | 能力 | 主な初期値 | 出典 |
| --- | --- | --- | --- |
| ジャッカルスター | 能力なし。全員から名前が黄色く見える。ジャッカルと一緒に勝利。ジャッカルが有効なときだけ配役 | - | P-P |
| ブックメーカー | 会議で自投票すると予想モード。次に投票した人が追放されれば的中 | 3 回的中で単独勝利 | P-P |
| 闇のうどん屋 | 1 ターンに規定数キルしてからファントムボタンで製麺。会議が始まらず完成すれば単独勝利 | 3 キル、製麺 5 秒、キルクール 25 秒 | P-P |

## 分かっている問題・注意

- ナイスサイエンティストが Mod なしの人の画面で消えて見えるかは未確認です。
- **イビルサイエンティスト**は本物の透明化を使います。本家はシェリフなど「本人の画面だけインポスター」の役職と相性が悪いとしてファントムを無効にしています。同時に出す場合は注意してください(未確認)。

## 前のフォーク(Town Of Host-P-P)から仕様が変わったところ

- ブックメーカーと闇のうどん屋の「単独勝利の優先度」の設定はありません(本家に仕組みがないため)。
- ナイスボタナーとイビルボタナーの会議は、死体通報と同じ処理を通ります。緊急ボタン同期などの本家の制限を受けます。
- ジャッカルスターは、ジャッカルが有効なときだけ配役されます。
- 潜伏者・ハイエナ・孤狼の開始直後のキルクールは、本家の「初手キルクール」の設定に従います。
- 救急隊員の結果は、会議の開始時に消されないようにしました。
- ナイスサイエンティストはタスクなしになりました。本人の画面ではファントム(インポスター側の役職)になるので、タスクができないためです。

## ビルドと導入

DLL は [Releases](https://github.com/kaikomziu/TownOfHost-KR/releases) にあります。BepInEx は含みません。

1. Among Us のフォルダをコピーします(遊んでいる本体は残しておきます)
2. コピー先に BepInEx 6(Unity IL2CPP・win-x64、確認した版は 6.0.0-be.735)を入れて、一度起動します
3. `TownOfHost.dll` を `BepInEx/plugins` に入れます

ソースからビルドする場合は、.NET 6 以降の SDK と、BepInEx を入れた Among Us が必要です。

```powershell
dotnet build -c Release -p:AmongUs="Among Us のフォルダ"
```

できた `bin/Release/net6.0/TownOfHost.dll` を、Among Us の `BepInEx/plugins` に入れます。遊んでいる本体ではなく、コピーしたフォルダで試してください。

## クレジット

- **フォーク元**: [TownOfHost](https://github.com/tukasa0001/TownOfHost) — tukasa0001 さんと開発に参加された皆さん
- **コード・役職の出典**
  - [TownOfHost-Pko](https://github.com/satokazoku/TownOfHost-Pko) — ファントムボタンを能力ボタンにする仕組み、ペット操作、v18/v19 対応などを移植・参考にしました(移植した場所にはコード内にコメントがあります)。TownOfHost-Pko は [TownOfHost_K](https://github.com/KYMario/TownOfHost-K) などを元にしています
  - [SuperNewRoles](https://github.com/SuperNewRoles/SuperNewRoles) — スター、イビルサイエンティスト、ナイスサイエンティスト
  - [Endless Host Roles](https://github.com/Gurge44/EndlessHostRoles) — ペットの自動付与は、TownOfHost-Pko がこちらを参考にしたものを移植しています
- **制作**: かるわか
- **開発の補助**: AI(Claude Code)で作成

本家のクレジットは [TOH の README](https://github.com/tukasa0001/TownOfHost#readme) を見てください。

変更履歴は [CHANGELOG.md](./CHANGELOG.md) にあります。

---

This mod is not affiliated with Among Us or Innersloth LLC, and the content contained therein is not endorsed or otherwise sponsored by Innersloth LLC. Portions of the materials contained herein are property of Innersloth LLC. © Innersloth LLC.

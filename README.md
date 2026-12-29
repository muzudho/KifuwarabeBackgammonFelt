# きふわらべバックギャモンフェルト

KifuwarabeBackgammonFelt は C# / .NET 10 のコンソール思考エンジンです。外部の対局室が出目を決め、エンジンはその出目で１ターンの手順をまとめて返します。[OasisBackgammon](https://github.com/muzudho/OasisBackgammon) と組み合わせて遊べます。

```powershell
dotnet run -c Release -- --self-test
# 保存した棋譜の出目・手番・合法手・結果を再検査する場合
dotnet run -c Release -- --verify-record C:/path/to/record.json
dotnet run -c Release
```

## Backgammon-GTP v1（この対局室用の独自拡張）

UTF-8 の標準入出力。命令は１行、応答は成功時 `= 内容`、失敗時 `? 理由` と空行です。例を１行ずつ送ってください。

```text
known_command backgammon-gtp-v1
clear_board
legal_moves 31
play first 31 8/5,6/5
genmove second 66
showboard
quit
```

- `first` は青（24→1）、`second` は琥珀（1→24）。両者同じ盤番号で、25 はバー、0 は上がり。手詰まりは `pass` です。
- `clear_board` は青から、`clear_board second` は琥珀から。開始時の振り直しと手番決定は対局室の担当です。出目は1〜6の２桁。ゾロ目も２桁で渡します。
- `play 色 出目 手順` と `genmove 色 出目` はともに局面を進めます。`showboard` は手番、青／琥珀のバー枚数、1〜24の枚数（正が青、負が琥珀）です。
- `name`、`version`、`protocol_version`、`list_commands`、`get_options` に対応。`setoption RandomOnly true` で全合法手順から等確率で選択します。`setoption Seed 73` で同点選択・ランダム手の乱数を固定できます。既定値は false と -1（自動）です。

通常は出目の両順を試し、最大限使える合法手順の中から、残り距離・上がり枚数・連続した壁・相手に取られやすい単独の駒を評価して選択します。相手の次の出目は読みません。１局先取、ダブルなし。進行保護のため1000ターンで引き分け。ルールの参考 [Backgammon Galore](https://www.bkgm.com/rules.html)。MIT License。

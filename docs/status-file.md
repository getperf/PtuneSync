# status.json の受付と残骸の扱い

URI で起動した実行（`run/*`）の結果は、要求ファイル（`request_file`）が指す `status.json` で返す。ここでは、新しい要求を受け付けるかどうかの規則を定める。

## 書き込み

- `status.json.tmp` に書いてから `status.json` へ置き換える（上書きの移動）
- 置き換えが `IOException`・`UnauthorizedAccessException` で失敗したら、間隔を倍に延ばして再試行する（100, 200, 400, 800, 1600 ms。6回まで、待ちは合計約3秒）。読み手のポーリングや、索引作成・ウイルス対策による一時的なロックをやり過ごすため
- 6回とも失敗したら、ERROR をログに残す。このとき `status.json` は直前の状態（`running` など）のまま残ることがある

## 受付の判定

新しい要求は、`status.json` の今の状態で次のように扱う。要求の同一性は `request_nonce`（なければ `request_id`）で判断する。

| 今の `phase` | 同じ要求 | 別の要求 |
|---|---|---|
| ファイルがない | 実行する | 実行する |
| `completed` | 実行しない（already completed） | 実行する |
| `accepted`・`running` | 実行しない（already running） | 実行しない（busy）。**ただし `updated_at` が 10 分以上前なら残骸とみなして実行する** |

- 残骸とみなして実行したときは、WARN ログ `Take over stale ... status` に、残骸の要求（`staleKey`）と `updated_at` を残す
- 同じ要求は、どれだけ古くても再実行しない（二重の push を防ぐ）
- `updated_at`（なければ `timestamp`）が読めないときは、残骸とみなさない
- 例外: `auth-login` の `accepted`・`running` は、90 秒たてば同じ要求でも再実行を許す（ブラウザでの認可を途中でやめた場合のため）
- 10 分は、ふだんの push（20 秒前後）より十分長い値として選んだ

判定は `PtuneSync/Protocol/RunStatusStalePolicy.cs`、書き込みの再試行は `PtuneSync/Infrastructure/FileUtils.cs` にある。

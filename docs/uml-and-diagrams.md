# Kiến trúc, UML Class Diagram & Sơ đồ động — ChessAI

Mọi tên lớp, phương thức và quan hệ trong tài liệu này khớp trực tiếp với mã nguồn sau đợt đại tu (không tính `*.Designer.cs`, `Program.cs`, DTO chỉ get/set hay enum 2 giá trị).

---

## 1. Package Diagram (Kiến trúc phân tầng DAG một chiều)

```mermaid
flowchart TB
    App["ChessGame.App (WinForms Presentation & Composition Root)"]
    Data["ChessGame.Data (JSON Persistence, Atomic Write, Backup)"]
    Core["ChessGame.Core (Pure OOP Domain, Rules, AI, Arcade Cards, Services)"]
    Tests["ChessGame.Tests (xUnit Headless Unit / Integration / Regression Tests)"]

    App --> Data
    App --> Core
    Data --> Core
    Tests --> Data
    Tests --> Core
```

- **0 Circular Dependency** giữa các project.
- **0 `System.Windows.Forms` / `System.Drawing`** trong `ChessGame.Core` và `ChessGame.Data`.

---

## 2. UML Class Diagram tổng thể (≥ 25 lớp/interface/enum thực chất, đủ 6 quan hệ UML)

```mermaid
classDiagram
    %% ===== INTERFACES =====
    class IAISolver {
        <<interface>>
        +FindBestMove(board, aiColor, depth, ct) MoveCommand
        +FindBestMoveTimed(board, aiColor, timeLimitMs, maxDepth, ct) MoveCommand
        +ScoreMove(board, move, aiColor, depth, ct) int
    }
    class IBoardCommand {
        <<interface>>
        +Execute(board, trackRepetition) void
        +Undo(board, trackRepetition) void
    }
    class IAccountWriter {
        <<interface>>
        +UpdateAccount(updated) void
    }
    class IAccountRepository {
        <<interface>>
        +Register(fullName, user, pass, nat) tuple
        +Authenticate(user, pass) tuple
        +SaveRemembered(username) void
        +LoadRemembered() UserAccountRecord
    }
    class IPracticeProgressRepository {
        <<interface>>
        +LoadUserProgress(username) Dictionary
        +RecordResult(username, level, won, undoCount) void
    }
    class IMatchHistoryRepository {
        <<interface>>
        +LoadAll() List
        +SaveAll(items) void
        +RecordResult(...) List
    }
    class ISaveStorage {
        <<interface>>
        +SaveGame(filePath, saveData) void
        +LoadGame(filePath) GameSaveDto
    }
    class INavigator {
        <<interface>>
        +ShowLogin(prefillUsername) void
        +ShowLobby() void
        +ShowGame(config, save) void
        +ShowProfile() void
    }

    %% ===== DOMAIN ENTITIES & VALUE OBJECTS =====
    class BoardState {
        -ChessPiece[,] _grid
        -Stack~MoveCommand~ _moveHistory
        -Dictionary~string,int~ _fenRepetitionCount
        -bool _lastMoveCleared
        +CurrentTurn PieceColor
        +HalfMoveClock int
        +ApplyMove(move, trackRepetition) void
        +UndoMove(move, trackRepetition) void
        +ApplyNullMove() bool
        +UndoNullMove(prevCleared) void
        +IsThreefoldRepetition() bool
        +ToFenString() string
    }
    class Position {
        +Row int
        +Col int
        +IsValid() bool
        +ToAlgebraic() string
    }
    class PlayerState {
        -List~PieceType~ _captured
        +DisplayName string
        +Captured IReadOnlyList
        +Capture(pieceType) void
        +RestoreCaptured(items) void
    }
    class ChessClock {
        +WhiteSeconds int
        +BlackSeconds int
        +Tick(side) bool
        +Restore(ws, bs) void
    }
    class ChessPiece {
        <<abstract>>
        +Color PieceColor
        +Type PieceType
        +CurrentPosition Position
        +HasMoved bool
        +GetPseudoLegalMoves(board)* List~Position~
        +Clone()* ChessPiece
    }
    class Pawn
    class Rook
    class Knight
    class Bishop
    class Queen
    class King

    %% ===== COMMAND, RULES, AI =====
    class MoveCommand {
        +From Position
        +To Position
        +MovedPiece ChessPiece
        +PreviousLastMoveCleared bool
        +Execute(board, trackRepetition) void
        +Undo(board, trackRepetition) void
    }
    class RuleEngine {
        <<static>>
        +IsSquareAttacked(board, target, attacker) bool
        +IsKingInCheck(board, kingColor) bool
        +GetValidMovesForColor(board, color) List
        +IsDrawRule(board) bool
        +EvaluateGameStatus(board, turnColor) GameStatus
        +EvaluateAfterCard(board, caster) tuple
    }
    class PieceFactory {
        <<static>>
        +CreateFromFenChar(ch, pos) ChessPiece
        +CreateBoardFromFen(fen) BoardState
    }
    class AISolver {
        -int MaxCheckExtensions
        +FindBestMove(...) MoveCommand
        +FindBestMoveTimed(...) MoveCommand
        +ScoreMove(...) int
    }
    class BotMoveSelector {
        <<static>>
        +SelectBotMove(board, aiSolver, ...) MoveCommand
        +UseLevels(levels) void
    }

    %% ===== ARCADE STRATEGY HIERARCHY =====
    class CardEffect {
        <<abstract>>
        +NeedsTarget bool
        +CanTarget(board, me, pos) bool
        +Use(board, me, target, first)* CardExecutionResult
        +GetScore(board, me) int
        +UseByBot(board, me) CardExecutionResult
    }
    class DestroyEffect
    class AdjacentStrikeEffect
    class SummonEffect
    class PromotePawnEffect
    class PawnSprintEffect
    class RetreatEffect
    class RoyalSwitchEffect
    class AllySwapEffect
    class KnightLeapEffect
    class DoubleTurnEffect
    class ArcadeCardEngine {
        <<static>>
        +ExecuteInstantCard(...) CardExecutionResult
        +ExecuteTargetedCard(...) CardExecutionResult
        +TryActivateBotHeldCard(...) bool
    }

    %% ===== SERVICES & REPOSITORIES =====
    class MatchRecordService {
        -IAccountWriter _accounts
        -IPracticeProgressRepository _practiceProgress
        -IMatchHistoryRepository _matchHistory
        +BuildAndRecordMatch(input, user) MatchResultSummary
    }
    class GameSaveValidator {
        <<static>>
        +Validate(save) void
        +ParseCardEvent(raw, boardText, desc) void
        +ParseTurnEvent(raw) PieceColor
    }
    class JsonAccountRepository
    class JsonPracticeProgressRepository
    class JsonMatchHistoryRepository
    class JsonSaveStorage

    %% ===== RELATIONSHIPS (6 UML types) =====
    %% 1. Inheritance / Generalization
    IAccountRepository --|> IAccountWriter
    ChessPiece <|-- Pawn
    ChessPiece <|-- Rook
    ChessPiece <|-- Knight
    ChessPiece <|-- Bishop
    ChessPiece <|-- Queen
    ChessPiece <|-- King
    CardEffect <|-- DestroyEffect
    DestroyEffect <|-- AdjacentStrikeEffect
    CardEffect <|-- SummonEffect
    CardEffect <|-- PromotePawnEffect
    CardEffect <|-- PawnSprintEffect
    CardEffect <|-- RetreatEffect
    CardEffect <|-- RoyalSwitchEffect
    CardEffect <|-- AllySwapEffect
    CardEffect <|-- KnightLeapEffect
    CardEffect <|-- DoubleTurnEffect

    %% 2. Realization
    MoveCommand ..|> IBoardCommand
    AISolver ..|> IAISolver
    JsonAccountRepository ..|> IAccountRepository
    JsonPracticeProgressRepository ..|> IPracticeProgressRepository
    JsonMatchHistoryRepository ..|> IMatchHistoryRepository
    JsonSaveStorage ..|> ISaveStorage

    %% 3. Composition (Whole-Part lifecycle owned)
    BoardState *-- ChessPiece : owns grid
    BoardState *-- MoveCommand : moveHistory

    %% 4. Aggregation (injected / shared reference)
    MatchRecordService o-- IAccountWriter
    MatchRecordService o-- IPracticeProgressRepository
    MatchRecordService o-- IMatchHistoryRepository

    %% 5. Association
    ChessPiece --> Position : CurrentPosition
    MoveCommand --> Position : From / To

    %% 6. Dependency
    AISolver ..> RuleEngine : uses
    BotMoveSelector ..> IAISolver : depends on
    GameSaveValidator ..> BoardState : replays on
    ArcadeCardEngine ..> CardEffect : delegates
```

---

## 3. State Machine Diagram (Vòng đời ván cờ & Guard chuyển trạng thái)

```mermaid
stateDiagram-v2
    [*] --> Playing : SetupInitialBoard() / RestoreMatch()
    Playing --> Playing : ValidMove [not Check & not Draw & not Mate]
    Playing --> Check : ValidMove [IsKingInCheck(nextTurn)]
    Check --> Playing : LegalEscapeMove [not IsKingInCheck]
    Check --> Check : LegalMove [still gives Check to nextTurn]
    Check --> Checkmate : NoValidMoves [inCheck == true]
    Playing --> Stalemate : NoValidMoves [inCheck == false]
    Playing --> Draw : IsDrawRule [HalfMoveClock >= 100 OR Threefold OR Insufficient]
    Check --> Draw : IsDrawRule [HalfMoveClock >= 100 OR Threefold OR Insufficient]
    Playing --> TimeOut : ChessClock.Tick() <= 0 [CanStillCheckmate]
    Playing --> Draw : ChessClock.Tick() <= 0 [not CanStillCheckmate]
    Checkmate --> [*] : RecordMatch()
    Stalemate --> [*] : RecordMatch()
    Draw --> [*] : RecordMatch()
    TimeOut --> [*] : RecordMatch()
```

---

## 4. Sequence Diagram 1 — Lượt đi AI bất đồng bộ (`IAISolver` + Null-Move + Check Extension)

```mermaid
sequenceDiagram
    actor User
    participant UI as GameView
    participant Clone as BoardAnalyzer
    participant Bot as BotMoveSelector
    participant AI as AISolver (IAISolver)
    participant Board as BoardState

    User->>UI: Hoàn tất nước đi hợp lệ
    UI->>Clone: CloneBoardForSimulation(_board)
    Clone-->>UI: simBoard (Prototype)
    UI->>Bot: Task.Run(SelectBotMove(..., _aiSolver, token))
    Bot->>AI: FindBestMove / FindBestMoveTimed(simBoard, color, ..., token)
    loop Iterative Deepening (depth = 1..maxDepth)
        AI->>Board: ApplyNullMove() [đảo lượt, tắt En Passant]
        AI->>AI: Minimax(depth-3, allowNullMove=false, checkExtLeft)
        AI->>Board: UndoNullMove(prevCleared)
        AI->>Board: move.Execute() / move.Undo()
    end
    AI-->>Bot: bestMove
    Bot-->>UI: nuocTrenBanNhap
    alt !IsDisposed && IsHandleCreated && !token.IsCancellationRequested
        UI->>UI: ThucHienNuocDi(aiMove)
    else Form đã đóng
        UI-->>UI: Bỏ qua cập nhật UI an toàn
    end
```

---

## 5. Sequence Diagram 2 — Khôi phục Save an toàn (`GameSaveValidator` trước `GameView`)

```mermaid
sequenceDiagram
    actor User
    participant Lobby as LobbyView
    participant Store as JsonSaveStorage
    participant Val as GameSaveValidator
    participant Nav as Form1 (INavigator)
    participant Game as GameView

    User->>Lobby: Nhấn "Chơi tiếp"
    Lobby->>Store: LoadGame(_savePath)
    alt JSON hỏng / thiếu quyền / không thấy file
        Store-->>Lobby: throw SaveCorruptedException
        Lobby-->>User: ChessMessageBox (không crash)
    else Đọc được DTO
        Store-->>Lobby: GameSaveDto
        Lobby->>Val: Validate(save)
        loop Từng event trong save.Moves
            Val->>Val: ParseCardEvent / ParseTurnEvent / FindMove
            Val->>Val: Execute trên simBoard
        end
        alt Dữ liệu nội dung hỏng (e2e5, thiếu Arcade, card: sai)
            Val-->>Lobby: throw SaveCorruptedException
            Lobby-->>User: ChessMessageBox + giữ nguyên file gốc
        else Hợp lệ toàn vẹn
            Val-->>Lobby: OK
            Lobby->>Nav: ShowGame(save.Config, save)
            Nav->>Game: new GameView(..., save, _services.AiSolver)
            Game-->>User: Hiển thị bàn cờ đã khôi phục
        end
    end
```

---

## 6. Sequence Diagram 3 — Kích hoạt Thẻ bài Arcade xuyên phân hệ (Strategy + `CanTarget` Guard)

```mermaid
sequenceDiagram
    actor User
    participant UI as GameView (ArcadeUI)
    participant Engine as ArcadeCardEngine
    participant Effect as CardEffect (Concrete)
    participant Board as BoardState
    participant Rule as RuleEngine

    User->>UI: Chọn thẻ & ô mục tiêu
    UI->>Engine: ExecuteTargetedCard(_board, color, card, target, first)
    Engine->>Effect: Use(board, color, target, first)
    Effect->>Effect: CanTarget(board, color, target) [bảo vệ bất biến]
    alt Mục tiêu không hợp lệ (VD: Vua, Tốt hàng cuối)
        Effect-->>Engine: Fail("Mục tiêu không hợp lệ")
        Engine-->>UI: Success = false (bàn cờ nguyên vẹn)
    else Mục tiêu hợp lệ
        Effect->>Board: SetPieceAt / Swap / Move (đặt HasMoved đúng)
        Effect-->>Engine: Ok(description, captured)
        Engine-->>UI: Success = true
        UI->>Rule: EvaluateAfterCard(_board, caster)
        Rule-->>UI: (GameStatus, CheckedSide)
    end
```

using Game.Shared;

namespace Game.Client;

public partial class MainPage : ContentPage {
    private readonly GameFieldDrawable field = new();
    private GameMessage? pendingMove;
    private int questionId;
    private readonly int[] boatChoices = { 1, 2, 3, 12, 13, 23 };
    private TcpGameClient? client;
    private GameMessage state = new();
    private int myId;
    private string winner = "";
    private bool closing;
    private CardInfo? selected;
    private Border? selectedFrame;

    public MainPage() {
        InitializeComponent();
        Board.Drawable = field;
        Boat.ItemsSource = new string[] { "Посмотреть лодку 1", "Посмотреть лодку 2",
            "Посмотреть лодку 3", "Поменять 1 и 2", "Поменять 1 и 3", "Поменять 2 и 3" };
        Boat.SelectedIndex = 0;
    }

    private async void OpenRules_Clicked(object sender, EventArgs args) {
        // Пока читаем правила, нельзя случайно нажать карту или поставить метку.
        Screens.IsEnabled = false;
        RulesPanel.IsVisible = true;
        await RulesScroll.ScrollToAsync(0, 0, false);
    }

    private void CloseRules_Clicked(object sender, EventArgs args) {
        RulesPanel.IsVisible = false;
        Screens.IsEnabled = true;
    }

    private void Layout_Clicked(object sender, EventArgs args) {
        // Полная ширина для игры, две колонки для показа практики №12.
        if (Grid.GetColumnSpan(MapFrame) == 2) {
            Grid.SetColumnSpan(MapFrame, 1);
            Grid.SetRow(Roster, 0);
            Grid.SetRowSpan(Roster, 2);
            LayoutButton.Text = "Во всю ширину";
        } else {
            Grid.SetColumnSpan(MapFrame, 2);
            Grid.SetRow(Roster, 1);
            Grid.SetRowSpan(Roster, 1);
            LayoutButton.Text = "Поле 2:1";
        }
        ResizeBoard();
    }

    private void PlayArea_SizeChanged(object sender, EventArgs args) {
        ResizeBoard();
    }

    private void ResizeBoard() {
        if (PlayArea.Width <= 0 || PlayArea.Height <= 0) return;

        double width = PlayArea.Width;
        if (Grid.GetColumnSpan(MapFrame) == 1)
            width = (width - PlayArea.ColumnSpacing) * 2 / 3;

        // Размер исходного поля 3588 × 960. Картинка и фишки меняют размер вместе.
        const double ratio = 3588.0 / 960;
        double maxHeight = Math.Max(1, PlayArea.Height - 225);
        double height = Math.Min(width / ratio, maxHeight);
        MapFrame.WidthRequest = height * ratio;
        MapFrame.HeightRequest = height;
    }

    private async void Connect_Clicked(object sender, EventArgs args) {
        if (client != null) return;
        string name = (NameEntry.Text ?? "").Trim();
        if (name.Length == 0) {
            ShowError("Введите имя героя.");
            return;
        }

        LoginError.IsVisible = false;
        ConnectButton.IsEnabled = false;
        var connection = new TcpGameClient();
        client = connection;
        connection.MessageReceived += OnMessageReceived;
        string reason = "Соединение с сервером закрыто.";
        try {
            await connection.ConnectAsync(name);
            await connection.ReceiveAsync();
        }
        catch (System.Net.Sockets.SocketException) {
            reason = "Не удалось подключиться. Запустите Game.Server.";
        }
        catch (Exception error) {
            reason = error.Message;
        }
        finally {
            // Старое соединение не должно закрыть новое при повторном входе.
            if (connection == client)
                Disconnect(reason);
        }
    }

    private Task OnMessageReceived(GameMessage message) {
        return MainThread.InvokeOnMainThreadAsync(() => ApplyMessageAsync(message));
    }

    private async Task ApplyMessageAsync(GameMessage message) {
        if (closing || client == null) return;
        switch (message.Type) {
            case "Players":
                myId = message.PlayerId;
                LoginPanel.IsVisible = false;
                GamePanel.IsVisible = true;
                field.CurrentId = 0;
                field.Players = message.Players!;
                Window.Title = "Цербер · " + Player.Find(field.Players, myId)?.Name;
                break;
            case "Start":
            case "GameState":
                var connection = client;
                EnablePlay(false);
                if (message.Type == "GameState" && message.Points == null)
                    await AnimateChangesAsync(message, connection);
                if (client != connection) return;
                state = message;
                field.Players = message.Players!;
                field.CurrentId = message.CurrentId;
                field.DogPosition = message.DogPosition;
                field.Speed = message.Speed;
                field.Rage = message.Rage;
                field.BoatSize = message.BoatSize;
                if (message.Points != null)
                    field.Points = message.Points;
                break;
            case "Choice":
                ShowQuestion(message);
                return;
            case "PointAdded":
                field.Points.Add(message.Point!);
                Board.Invalidate();
                return;
            case "Winner":
                winner = message.Text!;
                break;
            case "Error":
                if (myId == 0)
                    Disconnect(message.Text!);
                else {
                    Notice.Text = message.Text;
                    if (questionId != 0) TargetPanel.IsEnabled = true;
                    else EnablePlay(field.CurrentId == myId);
                }
                return;
        }
        RefreshGame();
    }

    private async Task AnimateChangesAsync(GameMessage message, TcpGameClient connection) {
        // Пока идёт анимация, рисуем старые позиции с поправкой на текущий кадр.
        foreach (Player after in message.Players!) {
            Player? before = Player.Find(field.Players, after.Id);
            if (before == null || before.Caught || before.Position == after.Position) continue;
            field.MovingId = after.Id;
            await AnimateAsync(before.Position, after.Position, false, connection);
            if (client != connection) return;
            before.Position = after.Position;
            field.MovingId = 0;
        }

        // Во время охоты пёс доходит до жертвы и отступает на ближайший знак.
        if (message.HuntEnd > 0) {
            await AnimateAsync(state.DogPosition, message.HuntEnd, true, connection);
            if (client != connection) return;
            field.Players = message.Players;
            await AnimateAsync(message.HuntEnd, message.DogPosition, true, connection);
        }
    }

    private async Task AnimateAsync(int start, int end, bool dog, TcpGameClient connection) {
        if (start == end) return;
        int frames = 10 + 4 * Math.Abs(end - start);
        for (int frame = 0; frame <= frames; frame++) {
            if (client != connection) return;
            float position = start + (end - start) * frame / (float)frames;
            if (dog)
                field.DogPosition = position;
            else
                field.MovingPosition = position;
            Board.Invalidate();
            await Task.Delay(16);
        }
    }

    private void RefreshGame() {
        CloseTargets();
        Board.Invalidate();
        Player? me = Player.Find(field.Players, myId);
        if (me == null) return;
        Player? current = Player.Find(field.Players, field.CurrentId);
        if (winner.Length > 0)
            TurnLabel.Text = winner;
        else if (current == null)
            TurnLabel.Text = "Ожидание игроков · " + field.Players.Count + " / 4";
        else if (current.Id == myId)
            TurnLabel.Text = "Ваш ход · " + me.Name;
        else
            TurnLabel.Text = "Ходит " + current.Name;

        Stats.Text = $"Ярость {field.Rage}/9     Скорость {field.Speed}     Цербер · {field.DogPosition}";
        if (field.BoatSize > 0)
            Stats.Text += $"     Мест в лодке · {field.BoatSize}";
        else
            Stats.Text += "     Лодки закрыты";

        Notice.Text = state.Text;
        if (string.IsNullOrEmpty(Notice.Text))
            Notice.Text = "Доберитесь до причала. Заполненная лодка отплывает в конце хода.";
        if (winner != "")
            Notice.Text = winner + ". Для новой партии всем нужно выйти.";
        Secret.Text = state.Secret;
        Secret.IsVisible = !string.IsNullOrEmpty(state.Secret);
        Boat.IsVisible = state.BoatSize == 0 && winner == "" && !me.Out;
        RefreshPlayers();
        RefreshCards(me);
    }

    private void RefreshPlayers() {
        CountLabel.Text = "Игроки   " + field.Players.Count + " / 4";
        PlayerRows.Clear();
        foreach (Player player in field.Players) {
            string name = (player.Seat + 1) + "   " + player.Name;
            if (player.Id == myId)
                name += " (вы)";
            string status = "Клетка " + player.Position;
            if (player.Position == GameMessage.Finish)
                status = "В лодке";
            if (player.Caught)
                status = "За Цербера";
            if (player.Out)
                status = "Выбыл";

            var row = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto) }, ColumnSpacing = 6 };
            row.Add(new Label { Text = name, TextColor = Color.FromArgb(player.Color),
                FontAttributes = FontAttributes.Bold, LineBreakMode = LineBreakMode.TailTruncation });
            row.Add(new Label { Text = status, TextColor = Color.FromArgb("#D8C6B2"), FontSize = 13 }, 1);
            PlayerRows.Add(row);
        }
    }

    private void RefreshCards(Player me) {
        Cards.Clear();
        selected = null;
        selectedFrame = null;
        Phase.Text = "Действие и до 1 бонуса";
        if (state.ActionPlayed)
            Phase.Text = "Бонус или завершение хода";
        if (state.BonusPlayed)
            Phase.Text = "Осталось действие";
        if (me.Out || winner != "") {
            Phase.Text = "Наблюдение";
            CardTitle.Text = "Ход недоступен";
        } else {
            bool myTurn = myId == field.CurrentId;
            for (int i = 1; i <= 4; i++)
                AddCard(CardInfo.Action(me, i), me.Used.Contains(i) || (myTurn && state.ActionPlayed));
            if (state.Hand != null) {
                foreach (string name in state.Hand)
                    AddCard(CardInfo.Bonus(name), myTurn && state.BonusPlayed);
            }
        }
        bool blocked = state.BonusPlayed && me.NoAffordableAction(state.Rage, state.Speed);
        End.IsVisible = field.CurrentId == myId && (state.ActionPlayed || blocked);
        if (blocked && field.CurrentId == myId)
            Phase.Text = "Нет оплаты · можно завершить ход";
        Top.IsVisible = Bottom.IsVisible = selected != null;
        EnablePlay(field.CurrentId == myId);
    }

    private void HandScroll_SizeChanged(object sender, EventArgs args) {
        foreach (Border frame in Cards.Children) {
            if (frame.Content is ImageButton button)
                ResizeCard(button);
        }
    }

    private void ResizeCard(ImageButton button) {
        // Оставляем место рамке и полосе прокрутки, чтобы низ карты не обрезался.
        double height = Math.Clamp(HandScroll.Height - 20, 48, 154);
        button.HeightRequest = height;
        button.WidthRequest = height * 5 / 7;
    }

    private void AddCard(CardInfo card, bool used) {
        var button = new ImageButton {
            Source = card.Image, Aspect = Aspect.AspectFit,
            BackgroundColor = Colors.Transparent, AutomationId = "Card" + Cards.Count
        };
        ResizeCard(button);
        var frame = new Border { Content = button, StrokeThickness = 2, Padding = 2, Stroke = Colors.Transparent };
        Cards.Add(frame);
        if (used) {
            frame.Opacity = 0.36;
            button.IsEnabled = false;
            return;
        }
        // Обработчик запоминает, какую карту изображает именно эта кнопка.
        button.Clicked += (sender, args) => SelectCard(card, frame);
        if (selected == null)
            SelectCard(card, frame);
    }

    private void SelectCard(CardInfo card, Border frame) {
        if (selectedFrame != null)
            selectedFrame.Stroke = Colors.Transparent;
        selectedFrame = frame;
        frame.Stroke = Color.FromArgb("#FFCF80");
        selected = card;
        CardTitle.Text = card.Title;
        Top.Text = card.Top;
        Bottom.Text = card.Bottom;
    }

    private void EnablePlay(bool enabled) {
        Top.IsEnabled = enabled;
        Bottom.IsEnabled = enabled;
        End.IsEnabled = enabled;
    }

    private async void Move_Clicked(object sender, EventArgs args) {
        // Все три кнопки отправляют ход. Только нижняя включает сильный эффект.
        bool strong = sender == Bottom;
        string? card = selected?.Key;
        if (sender == End)
            card = "End";
        if (client == null || field.CurrentId != myId || card == null || !Top.IsEnabled || pendingMove != null)
            return;

        EnablePlay(false);
        var move = new GameMessage { Card = card, Strong = strong };
        if (Boat.SelectedIndex >= 0)
            move.Boat = boatChoices[Boat.SelectedIndex];
        await ChooseOrSendAsync(move);
    }

    private async Task ChooseOrSendAsync(GameMessage move) {
        Player? actor = Player.Find(field.Players, myId);
        if (actor == null || client == null || field.CurrentId != myId) return;

        List<TargetChoice> choices = TargetChoice.ForMove(actor, move);
        for (int i = 0; i < choices.Count; i++) {
            if ((i == 0 && move.TargetId != 0) || (i == 1 && move.SecondTargetId != 0)) continue;

            bool bothDirections = move.Card == "Беспринципность" && move.Strong;
            // Из лодки тоже можно отступить. Для такого героя покажем только кнопку −2.
            List<Player> candidates = choices[i].Candidates(field.Players, actor, move.TargetId, bothDirections);
            if (candidates.Count == 0) break;

            pendingMove = move;
            TargetTitle.Text = CardTitle.Text + $"   ·   Выбор {i + 1} из {choices.Count}";
            FirstTarget.IsVisible = i == 1;
            if (i == 1)
                FirstTarget.Text = Player.Find(field.Players, move.TargetId)?.Name + "   ·   " + choices[0].Effect;
            TargetPrompt.Text = "Выбери героя · " + choices[i].Effect;
            if (bothDirections)
                TargetPrompt.Text = "Кого и куда переместить?";
            TargetRows.Clear();
            foreach (Player player in candidates)
                AddTargetRow(player, bothDirections);
            GamePanel.IsEnabled = false;
            TargetPanel.IsVisible = true;
            return;
        }

        // Отправляем одну команду, только когда игрок выбрал все цели.
        CloseTargets();
        var connection = client;
        try {
            await connection.PlayAsync(move);
        }
        catch (Exception error) {
            if (client == connection)
                Disconnect(error.Message);
        }
    }

    private void AddTargetRow(Player player, bool bothDirections) {
        string position = "клетка " + player.Position;
        if (player.Position == GameMessage.Finish)
            position = "в лодке";
        string name = player.Name + "   ·   " + position;
        var choose = new Button {
            Text = name, TextColor = Color.FromArgb(player.Color), BackgroundColor = Color.FromArgb("#403331"),
            HeightRequest = 46, AutomationId = "TargetSeat" + (player.Seat + 1)
        };
        choose.Clicked += async (sender, args) => await PickTargetAsync(player.Id, false);
        if (!bothDirections) {
            TargetRows.Add(choose);
            return;
        }

        var row = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star),
            new ColumnDefinition(60), new ColumnDefinition(60) }, ColumnSpacing = 6 };
        row.Add(new Label { Text = name, TextColor = Color.FromArgb(player.Color), VerticalOptions = LayoutOptions.Center });
        choose.Text = "+2";
        choose.IsEnabled = player.Position != GameMessage.Finish;
        row.Add(choose, 1);
        var back = new Button { Text = "−2", AutomationId = "BackSeat" + (player.Seat + 1) };
        back.Clicked += async (sender, args) => await PickTargetAsync(player.Id, true);
        row.Add(back, 2);
        TargetRows.Add(row);
    }

    private async Task PickTargetAsync(int id, bool back) {
        GameMessage? move = pendingMove;
        if (move == null || id == move.TargetId) return;
        if (move.TargetId == 0)
            move.TargetId = id;
        else
            move.SecondTargetId = id;
        move.Back = back;
        await ChooseOrSendAsync(move);
    }

    private void ShowQuestion(GameMessage message) {
        CloseTargets();
        EnablePlay(false);
        Notice.Text = message.Text;
        // Другие игроки видят только имя того, чей ответ нужен сейчас.
        if (message.Options == null && field.CurrentId != myId) return;
        questionId = message.QuestionId;
        TargetTitle.Text = "Розыгрыш карты";
        FirstTarget.IsVisible = false;
        TargetPrompt.Text = message.Text;
        TargetRows.Clear();
        if (message.Options != null) {
            for (int i = 0; i < message.Options.Count; i++) {
                int answer = i + 1;
                var button = new Button { Text = message.Options[i] };
                button.Clicked += async (sender, args) => await ReplyAsync(answer);
                TargetRows.Add(button);
            }
        }
        CancelTarget.IsVisible = field.CurrentId == myId;
        GamePanel.IsEnabled = false;
        TargetPanel.IsVisible = true;
    }

    private async Task ReplyAsync(int answer) {
        var connection = client;
        if (connection == null || questionId == 0 || !TargetPanel.IsEnabled) return;
        TargetPanel.IsEnabled = false;
        try {
            await connection.PlayAsync(new GameMessage { QuestionId = questionId, Answer = answer });
        }
        catch (Exception error) {
            if (client == connection) Disconnect(error.Message);
        }
    }

    private void CloseTargets() {
        questionId = 0;
        TargetPanel.IsEnabled = true;
        CancelTarget.IsVisible = true;
        pendingMove = null;
        TargetPanel.IsVisible = false;
        GamePanel.IsEnabled = true;
    }

    private async void CancelTarget_Clicked(object sender, EventArgs args) {
        if (questionId != 0) {
            await ReplyAsync(-1);
            return;
        }
        CloseTargets();
        EnablePlay(field.CurrentId == myId);
    }

    private async void Board_StartInteraction(object sender, TouchEventArgs args) {
        if (client == null || myId == 0 || winner.Length > 0 || args.Touches.Length == 0 ||
            Board.Width <= 0 || Board.Height <= 0)
            return;
        var connection = client;
        PointF touch = args.Touches[0];
        try {
            // Доли ширины и высоты одинаковы для окон разного размера.
            await connection.PlacePointAsync((float)(touch.X / Board.Width), (float)(touch.Y / Board.Height));
        }
        catch (Exception error) {
            if (client == connection)
                Disconnect(error.Message);
        }
    }

    private void ShowError(string reason) {
        LoginError.Text = reason;
        LoginError.IsVisible = reason.Length > 0;
    }

    private void Leave_Clicked(object sender, EventArgs args) {
        Disconnect("");
    }

    internal void OnWindowDestroying(object? sender, EventArgs args) {
        closing = true;
        Disconnect("");
    }

    private void Disconnect(string reason) {
        if (client != null) {
            client.MessageReceived -= OnMessageReceived;
            client.Dispose();
            client = null;
        }
        if (closing) return;
        RulesPanel.IsVisible = false;
        Screens.IsEnabled = true;
        CloseTargets();
        myId = 0;
        winner = "";
        state = new GameMessage();
        field.MovingId = 0;
        field.CurrentId = 0;
        field.Players.Clear();
        field.Points.Clear();
        Boat.SelectedIndex = 0;
        Window.Title = "Цербер";
        LoginPanel.IsVisible = true;
        GamePanel.IsVisible = false;
        ConnectButton.IsEnabled = true;
        ShowError(reason);
    }
}

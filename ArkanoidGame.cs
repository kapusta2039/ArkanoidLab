using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace ArkanoidLab;

internal sealed class ArkanoidGame : Game
{
    #region Константы
    private const int FieldWidth = 800;
    private const int FieldHeight = 600;
    private const int TopWall = 62;
    private const int PaddleWidth = 112;
    private const int PaddleHeight = 14;
    private const int PaddleY = 548;
    private const int BallSize = 12;
    private const int StartingLives = 3;
    private const int BrickColumns = 10;
    private const int BrickWidth = 62;
    private const int BrickHeight = 22;
    private const int BrickGap = 14;
    private const int FirstBrickY = TopWall + 44;
    private const float PaddleSpeed = 520f;
    private const float BallSpeed = 300f;
    private const int BrickRows = 5;
    #endregion
    private enum GameState
    {
        Ready,
        Playing,
        GameOver,
        Victory
    }

    private readonly List<Rectangle> _bricks = new();
    private SpriteBatch _spriteBatch = null!;
    private Texture2D _pixel = null!;


    private GameState _state = GameState.Ready;
    private int _lives;
    private float _paddleX;
    private Vector2 _ballPosition;
    private Vector2 _ballVelocity;

    //Ракетка
    private Rectangle PaddleBounds => new((int)_paddleX, PaddleY, PaddleWidth, PaddleHeight);
    //Мячик
    private Rectangle BallBounds => new((int)_ballPosition.X, (int)_ballPosition.Y, BallSize, BallSize);

    public ArkanoidGame()
    {
        _ = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = FieldWidth,
            PreferredBackBufferHeight = FieldHeight
        };
    }

    protected override void Initialize()
    {
        StartNewGame();
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    protected override void UnloadContent()
    {
        _pixel.Dispose();
        _spriteBatch.Dispose();
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboard = Keyboard.GetState();
        float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (keyboard.IsKeyDown(Keys.Escape))
        {
            Exit();
            return;
        }

        switch (_state)
        {
            case GameState.Ready:
                MovePaddle(keyboard, seconds);
                AttachBallToPaddle();

                if (keyboard.IsKeyDown(Keys.Space))
                {
                    _ballVelocity = Vector2.Normalize(new Vector2(0.5f, -1f)) * BallSpeed;
                    _state = GameState.Playing;
                }
                break;

            case GameState.Playing:
                MovePaddle(keyboard, seconds);
                UpdateBall(seconds);
                break;

            case GameState.GameOver:
            case GameState.Victory:
                if (keyboard.IsKeyDown(Keys.Enter))
                    StartNewGame();
                break;
        }

        base.Update(gameTime);
    }

    private void UpdateBall(float seconds)
    {
        Rectangle previousBall = BallBounds;
        MoveBall(seconds);
        BounceOffWalls();
        BounceOffPaddle(previousBall);
        HitBrick(previousBall);

        if (_bricks.Count == 0)
        {
            _state = GameState.Victory;
            return;
        }

        if (_ballPosition.Y >= FieldHeight)
        {
            _lives--;

            if (_lives == 0)
                _state = GameState.GameOver;
            else
            {
                _state = GameState.Ready;
                AttachBallToPaddle();
            }
        }
    }

    private void MovePaddle(KeyboardState keyboard, float seconds)
    {
        if (keyboard.IsKeyDown(Keys.Left))
            _paddleX -= PaddleSpeed * seconds;
        if (keyboard.IsKeyDown(Keys.Right))
            _paddleX += PaddleSpeed * seconds;
        
        _paddleX = Math.Clamp(_paddleX, 0f, FieldWidth - PaddleWidth);
    }

    private void MoveBall(float seconds)
    {
        _ballPosition.X += _ballVelocity.X * seconds;
        _ballPosition.Y += _ballVelocity.Y * seconds;
    }

    private void BounceOffWalls()
    {
        if (_ballPosition.X <= 0 || _ballPosition.X + BallSize >= FieldWidth)
            _ballVelocity.X = -_ballVelocity.X;
        
        if (_ballPosition.Y <= 0)
            _ballVelocity.Y = -_ballVelocity.Y;
    }

    private void BounceOffPaddle(Rectangle previousBall)
    {
        Rectangle ball = BallBounds;
        Rectangle paddle = PaddleBounds;
        bool crossesTop = previousBall.Bottom <= paddle.Top && ball.Bottom >= paddle.Top;
        bool overlapsHorizontally = ball.Right > paddle.Left && ball.Left < paddle.Right;

        if (_ballVelocity.Y <= 0 || !crossesTop || !overlapsHorizontally)
            return;

        _ballPosition.Y = paddle.Top - ball.Height;

        float offset = Math.Clamp((ball.Center.X - paddle.Center.X) / (paddle.Width / 2f), -1f, 1f);
        _ballVelocity = Vector2.Normalize(new Vector2(offset, -1f)) * BallSpeed;
    }

    private void HitBrick(Rectangle previousBall)
    {
        Rectangle ball = BallBounds;

        foreach (var brick in _bricks)
        {
            if (ball.Intersects(brick))
            {
                if (previousBall.Bottom <= brick.Top)
                {
                    _ballPosition.Y = brick.Top - ball.Height;
                    _ballVelocity.Y = -_ballVelocity.Y;
                }
                else if (previousBall.Right <= brick.Left && ball.Right >= brick.Left)
                {
                    _ballPosition.X = brick.Left - ball.Width;
                    _ballVelocity.X = -_ballVelocity.X;
                }
                else if (previousBall.Left >= brick.Right && ball.Left <= brick.Right)
                {
                    _ballPosition.X = brick.Right;
                    _ballVelocity.X = -_ballVelocity.X;
                }

                _bricks.Remove(brick);
                break;
            }
        }
    }

    private void StartNewGame()
    {
        _lives = StartingLives;
        _paddleX = (FieldWidth - PaddleWidth) / 2f;
        _state = GameState.Ready;
        AttachBallToPaddle();
        
        _bricks.Clear();
        
        float brickHeightWithGap = BrickHeight + BrickGap;
        int startY = FirstBrickY;
        
        for (int row = 0; row < BrickRows; row++)
        {
            int currentBrickHeight = BrickHeight;
            int currentBrickGap = (row == BrickRows - 1) ? 0 : BrickGap;
            
            float rowWidthWithGaps = BrickColumns * BrickWidth + (BrickColumns - 1) * BrickGap;
            float startX = (FieldWidth - rowWidthWithGaps) / 2f;
            
            for (int col = 0; col < BrickColumns; col++)
            {
                _bricks.Add(new Rectangle(
                    (int)(startX + col * (BrickWidth + BrickGap)),
                    startY,
                    BrickWidth,
                    currentBrickHeight));
            }

            startY += (int)brickHeightWithGap;
        }
    }

    private void AttachBallToPaddle()
    {
        _ballPosition = new Vector2(_paddleX + (PaddleWidth - BallSize) / 2f, PaddleY - BallSize - 3);
        _ballVelocity = Vector2.Zero;
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(17, 24, 39));
        _spriteBatch.Begin();

        for (int i = 0; i < _lives; i++)
            DrawRectangle(new Rectangle(20 + i * 30, 20, BallSize, BallSize), Color.Red);
        
        foreach (var brick in _bricks)
            DrawRectangle(brick, new Color(196, 57, 43));

        DrawRectangle(PaddleBounds, new Color(167, 139, 250));
        DrawRectangle(BallBounds, Color.White);

        _spriteBatch.End();
        base.Draw(gameTime);
    }

    private void DrawRectangle(Rectangle rectangle, Color color)
    {
        _spriteBatch.Draw(_pixel, rectangle, color);
    }
}
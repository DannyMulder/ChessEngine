using Microsoft.AspNetCore.SignalR;

namespace ChessAPi
{
    public class Queue(UserData data, string connectionId)
    {
        public UserData Data { get; set; } = data;
        public string ConnectionId { get; set; } = connectionId;
    }
    public class QueueManager(
        GameManager gameManager,
        IHubContext<ChessHub> hub
    )
    {
        public List<Queue> Queues { get; private set; } = [];

        public Queue? GetQueue(string token) => Queues.FirstOrDefault(queue => queue.Data.Token == token);

        public async Task<bool> HandleQueue(string connectionId, string token)
        {
            await Task.Delay(500);

            Queue? inQueue = GetQueue(token);
            if (inQueue != null)
            {
                Queues.Remove(inQueue);
                return false;
            } else
            {
                var queue = new Queue(new UserData { Token = token }, connectionId);
                Queues.Add(queue);

                if (Queues.Count >= 2)
                {
                    var queue1 = Queues[0];
                    var queue2 = Queues[1];
                    Queues.Remove(queue1);
                    Queues.Remove(queue2);
                    await StartGame(queue1, queue2);
                }

                return true;
            }
        }

        public async Task StartGame(Queue queue1, Queue queue2)
        {
            string gameId = Guid.NewGuid().ToString();

            Game game = new(gameId, queue1.Data, queue2.Data);

            gameManager.Add(game);

            await hub.Groups.AddToGroupAsync(queue1.ConnectionId, gameId);
            await hub.Groups.AddToGroupAsync(queue2.ConnectionId, gameId);

            await hub.Clients.Client(queue1.ConnectionId)
                .SendAsync("GameStarted", gameId, true);

            await hub.Clients.Client(queue2.ConnectionId)
                .SendAsync("GameStarted", gameId, false);
        }
    }
}

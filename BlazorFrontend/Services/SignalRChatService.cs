using Microsoft.AspNetCore.SignalR.Client;
using BlazorFrontend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Components;
using System.Text.Json;

namespace BlazorFrontend.Services
{
    public class SignalRChatService : IAsyncDisposable
    {
        private readonly HubConnection _hubConnection;
        private readonly ILogger<SignalRChatService> _logger;
        private readonly IServiceProvider _serviceProvider;
        private bool _isStarted = false;
        private readonly SemaphoreSlim _startLock = new(1, 1);

        public SignalRChatService(HubConnection hubConnection, ILogger<SignalRChatService> logger, IServiceProvider serviceProvider)
        {
            _hubConnection = hubConnection;
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        public event Action<ChatMessageResponse>? OnMessageReceived;
        public event Action<string>? OnErrorReceived;
        public event Action<string, string, int>? OnUserTyping;
        public event Action<string, int>? OnUserStoppedTyping;
        public event Func<Task>? OnChatListUpdate;
        public event Action<ChatMessageResponse>? OnMessageDeleted;

        public async Task StartAsync()
        {
            await _startLock.WaitAsync();
            try
            {
                if (_isStarted) return;

                if (_hubConnection.State == HubConnectionState.Disconnected)
                {
                    RemoveAllHandlers();

                    _hubConnection.On<object>("ReceiveMessage", HandleMessageReceived);
                    _hubConnection.On<string>("ReceiveError", HandleErrorReceived);
                    _hubConnection.On<object>("UserTyping", HandleUserTyping);
                    _hubConnection.On<object>("UserStoppedTyping", HandleUserStoppedTyping);
                    _hubConnection.On("UpdateChatList", HandleChatListUpdate);
                    _hubConnection.On<object>("MessageDeleted", HandleMessageDeleted);

                    _hubConnection.Reconnecting += OnReconnecting;
                    _hubConnection.Reconnected += OnReconnected;
                    _hubConnection.Closed += OnClosed;

                    await _hubConnection.StartAsync();
                    _isStarted = true;
                    _logger.LogInformation("SignalR connected successfully. Connection ID: {ConnectionId}", _hubConnection.ConnectionId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start SignalR connection");
                throw;
            }
            finally
            {
                _startLock.Release();
            }
        }

        private void RemoveAllHandlers()
        {
            try
            {
                _hubConnection.Remove("ReceiveMessage");
                _hubConnection.Remove("ReceiveError");
                _hubConnection.Remove("UserTyping");
                _hubConnection.Remove("UserStoppedTyping");
                _hubConnection.Remove("UpdateChatList");
                _hubConnection.Remove("MessageDeleted");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error removing SignalR handlers");
            }
        }

        private void HandleMessageReceived(object message)
        {
            try
            {
                var msg = JsonSerializer.Deserialize<ChatMessageResponse>(
                    message.ToString() ?? "{}",
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );
                if (msg != null)
                {
                    _logger.LogInformation("Message received: {Content} from user {UserId}", msg.Content, msg.UserId);
                    OnMessageReceived?.Invoke(msg);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deserializing message");
            }
        }

        private void HandleMessageDeleted(object message)
        {
            try
            {
                var msg = JsonSerializer.Deserialize<ChatMessageResponse>(
                    message.ToString() ?? "{}",
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );
                if (msg != null)
                {
                    _logger.LogInformation("Message deleted: {MessageId}, forMe: {DeletedForMe}", msg.Id, msg.DeletedForMe);
                    OnMessageDeleted?.Invoke(msg);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deserializing deleted message");
            }
        }

        private void HandleErrorReceived(string error)
        {
            _logger.LogError("SignalR error: {Error}", error);
            OnErrorReceived?.Invoke(error);
        }

        private void HandleUserTyping(object data)
        {
            try
            {
                var typingData = JsonSerializer.Deserialize<TypingData>(
                    data.ToString() ?? "{}",
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );
                if (typingData != null)
                    OnUserTyping?.Invoke(typingData.UserId, typingData.UserName, typingData.ChatId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deserializing typing data");
            }
        }

        private void HandleUserStoppedTyping(object data)
        {
            try
            {
                var typingData = JsonSerializer.Deserialize<TypingData>(
                    data.ToString() ?? "{}",
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );
                if (typingData != null)
                    OnUserStoppedTyping?.Invoke(typingData.UserId, typingData.ChatId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deserializing stop typing data");
            }
        }

        private async Task HandleChatListUpdate()
        {
            _logger.LogInformation("Chat list update requested");
            if (OnChatListUpdate != null)
            {
                await OnChatListUpdate.Invoke();
            }
        }

        private Task OnReconnecting(Exception? ex)
        {
            _logger.LogWarning(ex, "SignalR reconnecting...");
            return Task.CompletedTask;
        }

        private Task OnReconnected(string? connectionId)
        {
            _logger.LogInformation("SignalR reconnected. Connection ID: {ConnectionId}", connectionId);
            return Task.CompletedTask;
        }

        private Task OnClosed(Exception? ex)
        {
            _logger.LogError(ex, "SignalR connection closed");
            _isStarted = false;
            return Task.CompletedTask;
        }

        public async Task JoinChat(int chatId)
        {
            try
            {
                if (_hubConnection.State == HubConnectionState.Connected)
                {
                    await _hubConnection.InvokeAsync("JoinChat", chatId);
                    _logger.LogInformation("Joined chat: {ChatId}", chatId);
                }
                else
                {
                    _logger.LogWarning("Cannot join chat {ChatId}. Hub is not connected. State: {State}", chatId, _hubConnection.State);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error joining chat {ChatId}", chatId);
            }
        }

        public async Task LeaveChat(int chatId)
        {
            try
            {
                if (_hubConnection.State == HubConnectionState.Connected)
                {
                    await _hubConnection.InvokeAsync("LeaveChat", chatId);
                    _logger.LogInformation("Left chat: {ChatId}", chatId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error leaving chat {ChatId}", chatId);
            }
        }

        public async Task SendMessage(int chatId, string content, List<string>? taggedLlamaIds = null)
        {
            try
            {
                if (_hubConnection.State == HubConnectionState.Connected)
                {
                    await _hubConnection.InvokeAsync("SendMessage", chatId, content, taggedLlamaIds);
                    _logger.LogInformation("Message sent to chat {ChatId}: {Content}", chatId, content);
                }
                else
                {
                    _logger.LogWarning("Cannot send message. Hub is not connected. State: {State}", _hubConnection.State);
                    throw new InvalidOperationException("SignalR connection is not established");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending message to chat {ChatId}", chatId);
                throw;
            }
        }

        public async Task DeleteMessage(int messageId, bool deleteForEveryone)
        {
            try
            {
                if (_hubConnection.State == HubConnectionState.Connected)
                {
                    await _hubConnection.InvokeAsync("DeleteMessage", messageId, deleteForEveryone);
                    _logger.LogInformation("Message {MessageId} deletion requested, forEveryone: {ForEveryone}", messageId, deleteForEveryone);
                }
                else
                {
                    _logger.LogWarning("Cannot delete message. Hub is not connected. State: {State}", _hubConnection.State);
                    throw new InvalidOperationException("SignalR connection is not established");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting message {MessageId}", messageId);
                throw;
            }
        }

        public async Task StartTyping(int chatId)
        {
            try
            {
                if (_hubConnection.State == HubConnectionState.Connected)
                {
                    await _hubConnection.InvokeAsync("StartTyping", chatId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting typing in chat {ChatId}", chatId);
            }
        }

        public async Task StopTyping(int chatId)
        {
            try
            {
                if (_hubConnection.State == HubConnectionState.Connected)
                {
                    await _hubConnection.InvokeAsync("StopTyping", chatId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping typing in chat {ChatId}", chatId);
            }
        }

        public async Task StopAsync()
        {
            try
            {
                if (_hubConnection.State != HubConnectionState.Disconnected)
                {
                    await _hubConnection.StopAsync();
                    _isStarted = false;
                    _logger.LogInformation("SignalR connection stopped");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping SignalR connection");
            }
        }

        public HubConnectionState GetConnectionState() => _hubConnection.State;

        public async ValueTask DisposeAsync()
        {
            await StopAsync();
            _startLock?.Dispose();
        }

        private class TypingData
        {
            public string UserId { get; set; } = string.Empty;
            public string UserName { get; set; } = string.Empty;
            public int ChatId { get; set; }
        }
    }
}
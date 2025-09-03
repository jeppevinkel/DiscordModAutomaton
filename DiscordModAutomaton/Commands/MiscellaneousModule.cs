using System.Text;
using Anthropic.SDK;
using Anthropic.SDK.Constants;
using Anthropic.SDK.Messaging;
using DiscordModAutomaton.Extensions;
using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;

namespace DiscordModAutomaton.Commands;

public class MiscellaneousModule(AnthropicClient anthropicClient) : ApplicationCommandModule<ApplicationCommandContext>
{
    [SlashCommand("ping", "Pong!")]
    public async Task Ping()
    {
        await RespondAsync(InteractionCallback.DeferredMessage());

        string displayName = Context.User.GetDisplayName();

        var response = await AskAnthropic($"{displayName} used the ping command. Respond with a pong of your own choosing. Make it creative and fun. Only respond with your pong and nothing else.");
        
        var embed = new EmbedProperties()
        {
            Title = "Pong!",
            Description = response,
            Color = new Color(0x00FF00)
        };

        await ModifyResponseAsync(message =>
        {
            message.Embeds = [embed];
        });
    }
    
    [SlashCommand("summarize", "Summarize what happened since your last message, or the last X messages.")]
    public async Task Summarize([SlashCommandParameter(MinLength = 1, MaxLength = 1000, Description = "The amount of messages to summarize.")] int? messages = null)
    {
        var deferredMessage = await RespondAsync(InteractionCallback.DeferredMessage());

        var displayName = Context.User.GetDisplayName();
        List<RestMessage> messagesToSummarize = [];
        
        await foreach (RestMessage message in Context.Channel.GetMessagesAsync())
        {
            if (messagesToSummarize.Count == 0 && message.Author.Id == Context.Client.Id)
            {
                continue;
            }
            if (messages is null && message.Author.Id == Context.User.Id || messagesToSummarize.Count >= 1000)
            {
                break;
            }
            if (messages is not null && messagesToSummarize.Count >= messages)
            {
                break;
            }
            
            messagesToSummarize.Insert(0, message);
        }

        var messageStringBuilder = new StringBuilder(
            $"{displayName} has used the summarize command. You will receive a list of messages below, and your task is to provide a brief summary of everything that happened. Keep the summary below 2000 characters.\n");
        
        foreach (RestMessage message in messagesToSummarize)
        {
            messageStringBuilder.AppendLine($"""
                                             # BEGIN MESSAGE
                                             Author: {message.Author.GetDisplayName()}
                                             Created: {message.CreatedAt}
                                             Edited: {message.EditedAt}
                                             # BEGIN CONTENT
                                             {message.Content}
                                             # END CONTENT
                                             # END MESSAGE
                                             
                                             """);
        }

        messageStringBuilder.AppendLine("Provide the summary as a single message, and do not include any other information.");
        
        Console.WriteLine(messageStringBuilder.ToString());

        var response = await AskAnthropic(messageStringBuilder.ToString());

        if (response.Length > 2000)
        {
            response = response[..1997];
            response += "...";
        }

        await ModifyResponseAsync(message =>
        {
            message.Content = response;
        });
    }

    [UserCommand("Judge")]
    public async Task JudgeUser(User user)
    {
        await RespondAsync(InteractionCallback.DeferredMessage());

        string displayName = user.GetDisplayName();

        var response = await AskAnthropic($"""
                                           You must pass judgement upon whether the user is a good boi or a bad boi based on this information on them:
                                           Name: {displayName}
                                           ID: {user.Id}

                                           Respond with only a message about the user's judgement.
                                           Do not include any other information.
                                           Be quippy in your response.
                                           """);

        await ModifyResponseAsync(message =>
        {
            message.Content = response;
        });
    }

    [MessageCommand("Judge")]
    public async Task JudgeMessage(RestMessage message)
    {
        await RespondAsync(InteractionCallback.DeferredMessage());
        
        var displayName = message.Author.GetDisplayName();

        var response = await AskAnthropic($"""
                                           You must pass judgement upon whether this message passes the vibe check based on this information:
                                           Author: {displayName}
                                           ID: {message.Author.Id}
                                           Content: {message.Content}

                                           Respond with only a message about the user's judgement.
                                           Do not include any other information.
                                           Be quippy in your response.
                                           """);
        
        await ModifyResponseAsync(message =>
        {
            message.Content = response;
        });
    }

    private async Task<string> AskAnthropic(string question)
    {
        MessageResponse? response = await anthropicClient.Messages.GetClaudeMessageAsync(new MessageParameters()
        {
            Model = AnthropicModels.Claude4Sonnet,
            MaxTokens = 4000,
            Messages =
            [
                new Message()
                {
                    Role = RoleType.User,
                    Content = new List<ContentBase>()
                    {
                        new TextContent()
                        {
                            Text = question
                        }
                    }
                }
            ]
        });
        
        return response.Message.ToString();
    }
}
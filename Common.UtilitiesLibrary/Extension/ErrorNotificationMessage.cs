using CommunityToolkit.Mvvm.Messaging.Messages;
using System;
using System.Collections.Generic;
using System.Text;

namespace Common.UtilitiesLibrary.Extension
{
    /*
     // 在需要发送通知的位置：
WeakReferenceMessenger.Default.Send(new ErrorNotificationMessage("客户端连接异常\n" + e.Message));


    // 发送示例：
WeakReferenceMessenger.Default.Send(
    new ErrorNotificationMessage("客户端连接异常\n" + e.Message, "ClientHelper"));


    using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;

public class MainViewModel : ObservableRecipient
{
    // 确保ViewModel参与消息传递
    public MainViewModel()
    {
        // 注册错误通知消息接收
        Messenger = WeakReferenceMessenger.Default;
        Messenger.Register<ErrorNotificationMessage>(this, OnErrorReceived);
    }

    // 消息传递器
    public IWeakReferenceMessenger Messenger { get; }

    // 错误消息处理方法
    private void OnErrorReceived(object recipient, ErrorNotificationMessage message)
    {
        // 处理错误通知（如更新UI、记录日志）
        ErrorMessage = message.Value; // 假设ViewModel有ErrorMessage属性
        // 或调用UI层的通知方法
    }

    // 可选：在ViewModel销毁时取消注册
    protected override void OnDestroy()
    {
        Messenger.Unregister<ErrorNotificationMessage>(this);
        base.OnDestroy();
    }
}

    <!-- WPF示例：通过绑定显示错误消息 -->
<TextBlock Text="{Binding ErrorMessage}" Foreground="Red" />

<!-- 或通过样式触发器显示通知控件 -->
<ControlTemplate.Triggers>
    <Trigger Property="ErrorMessage" Value="{x:Null}">
        <Setter Property="Visibility" Value="Collapsed" />
    </Trigger>
</ControlTemplate.Triggers>
     */
    /// <summary>
    /// 绑定通知
    /// </summary>
    public class ErrorNotificationMessage : ValueChangedMessage<string>
    {
        public ErrorNotificationMessage(string errorMessage)
            : base(errorMessage) { }
    }

    /// <summary>
    /// 带上下文的错误通知消息
    /// </summary>
    public class ErrorMessageNotificationMessage : ValueChangedMessage<(string ErrorMessage, string Source)>
    {
        public ErrorMessageNotificationMessage(string errorMessage, string source)
            : base((errorMessage, source)) { }
    }

}

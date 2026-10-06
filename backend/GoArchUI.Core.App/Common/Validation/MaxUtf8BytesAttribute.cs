using System;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace GoArchUI.Core.App.Common.Validation;

/// <summary>
/// Caps a string by its UTF-8 size instead of its character count ([MaxLength] counts characters,
/// while BCrypt reads bytes: "ç" is one character but two bytes). Null is left to [Required].
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class MaxUtf8BytesAttribute(int maxBytes) : ValidationAttribute
{
    public int MaxBytes { get; } = maxBytes;

    public override bool IsValid(object value)
        => value is not string text || Encoding.UTF8.GetByteCount(text) <= MaxBytes;

    public override string FormatErrorMessage(string name)
        => $"The field {name} cannot exceed {MaxBytes} bytes; accented letters and symbols take more than one.";
}

using System;
using ManufacturingAiAssistant.Core.Enums;
using ManufacturingAiAssistant.Core.Models;

namespace ManufacturingAiAssistant.Core.Interfaces
{
    public interface IScreenCaptureService
    {
        Task<byte[]> CaptureAsync(CaptureMode captureMode, CaptureRegion? customRegion = null);
    }
}

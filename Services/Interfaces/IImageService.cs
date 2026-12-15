using Microsoft.AspNetCore.Http;

namespace EcoLink.Services.Interfaces;

// حفظ الصور بـ wwwroot/uploads (أي ميزة بتحتاج صور بتستخدمه)
public interface IImageService
{
    // رسالة الخطأ، أو null إذا الصورة تمام (أو ما في صورة)
    string? Validate(IFormFile? file);

    // بيحفظ الصورة باسم جديد وبيرجّع الرابط: /uploads/<folder>/<guid>.jpg
    Task<string> SaveAsync(IFormFile file, string folder);

    // بيحذف صورة قديمة (إذا موجودة)
    void Delete(string? url);
}

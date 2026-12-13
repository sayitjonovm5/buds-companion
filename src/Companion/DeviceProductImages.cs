using System;
using System.Collections.Generic;

namespace BudsCompanion;

internal static class DeviceProductImages
{
    // Public image URLs published by Xiaomi. Keep the exact model and edition paired with its image.
    internal static IReadOnlyDictionary<string, string> Urls { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Redmi Buds 3"] = "https://i01.appmifile.com/v1/MI_18455B3E4DA706226CF7535A58E875F0267/pms_1666842286.09448304.png",
        ["Redmi Buds 3 Lite"] = "https://i01.appmifile.com/v1/MI_18455B3E4DA706226CF7535A58E875F0267/pms_1666841110.14346307.png",
        ["Redmi Buds 3 Pro"] = "https://i01.appmifile.com/v1/MI_18455B3E4DA706226CF7535A58E875F0267/pms_1666842127.11379990.png",
        ["Redmi Buds 4"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/196725e1a4d4ad3320e6b4f794c03ee5-white.png",
        ["Redmi Buds 4 Lite"] = "https://i02.appmifile.com/809_operator_sg/29/03/2023/747098d1eea953f17c035ca64dada7d7.png",
        ["Redmi Buds 4 Pro"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/e688c1ee0aa9a288b4d13d2bb1946bab-black.png",
        ["Redmi Buds 4 Active"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/c6d960ba46208125c07ab53e46e3fbcc-black.png",
        ["Redmi Buds 5"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/74779914e6f8265aafc5602547105f4e.png",
        ["Redmi Buds 5 Pro"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/645680cd46d75c8000e64c7e8e3db719-white.png",
        ["Redmi Buds 6"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/O77gl_%E9%A6%96%E9%A1%B5_%E7%99%BD%E8%89%B2.png",
        ["Redmi Buds 6 Active"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/N79%E9%BB%91.png",
        ["Redmi Buds 6 Lite"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/%E9%BB%91%E8%89%B2.png",
        ["Redmi Buds 6 Play"] = "https://i02.appmifile.com/348_operator_sg/15/10/2024/fbe860ccaef3dd5875f5169845faeca3.png",
        ["Redmi Buds 6 Pro"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/O76_%E5%9B%BD%E9%99%85%E7%99%BD%E8%89%B2.png",
        ["Redmi Buds 8"] = "https://i02.appmifile.com/630_operator_sg/08/05/2026/c00a4b165966f00053851ded381a7d19.png",
        ["Redmi Buds 8 Active"] = "https://cdn.alsgp0.fds.api.mi-img.com/static-files/tws_icon/APP%E8%AE%BE%E7%BD%AE%E9%A1%B5%E4%B8%BB%E9%A1%B5-%E7%99%BD.png",
        ["Redmi Buds 8 Lite"] = "https://i02.appmifile.com/249_operatorx_operatorx_xm/05/01/2026/0decc61ecd6fefe2b02f1bc5caa341d7.png",
        ["Redmi Buds 8 Pro"] = "https://cdn.alsgp0.fds.api.mi-img.com/static-files/tws_icon/%E9%A6%96%E9%A1%B5%E8%AE%BE%E5%A4%87%E5%9B%BE-%E7%99%BD.png",
        ["Xiaomi Buds 3"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/e182de8e5cefafe4f910885d5029bb26-white.png",
        ["Xiaomi Buds 3 Star Wars"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/765774863db308b19b896ebb8fbd95c7.png",
        ["Xiaomi Buds 3T Pro"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/cc84f8a82eb63c0dc06bed46886308fe-white.png",
        ["Xiaomi Buds 4"] = "https://cdn.cnbj1.fds.api.mi-img.com/product-images/xiaomibuds4teqz85/banner_1.jpg",
        ["Xiaomi Buds 4 Pro"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/c0b1a2503b5378aee27081219fc31479-golden.png",
        ["Xiaomi Buds 5"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/N75_0611_%E5%9B%BD%E9%99%85%E7%99%BD.png",
        ["Xiaomi Buds 5 Pro"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/O71btg_%E9%A6%96%E9%A1%B5%E8%AE%BE%E5%A4%87%E5%9B%BE__%E7%99%BD%E8%89%B2.png",
        ["Xiaomi Buds 5 Pro Wi-Fi"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/O71g_%E9%A6%96%E9%A1%B5%E8%AE%BE%E5%A4%87%E5%9B%BE__%E9%BB%91%E8%89%B2.png",
        ["Xiaomi Buds 6"] = "https://i02.appmifile.com/984_operatorx_operatorx_opx/13/05/2026/3e521e3c0bc36fd7b25e3a8e65c69929.png",
        ["Xiaomi Clip"] = "https://i02.appmifile.com/401_operator_sg/23/09/2026/4ca442cebed29de4bee3dd82ff1cbaa5.jpg",
        ["Xiaomi OpenWear Stereo"] = "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/N74A%20%E9%A6%99%E6%A7%9F%E9%87%91.png",
        ["Xiaomi OpenWear Stereo Pro"] = "https://cdn.alsgp0.fds.api.mi-img.com/static-files/tws_icon/O74%20APP%E4%B8%BB%E9%A1%B5%20%E9%94%96%E8%89%B2-%E5%9B%BD%E9%99%85.png",
    };
}

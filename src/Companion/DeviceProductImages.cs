using System;
using System.Collections.Generic;
using Windows.Foundation;

namespace BudsCompanion;

internal sealed record ProductImage(string Url, Rect Bounds);

internal static class DeviceProductImages
{
    // Xiaomi product images, with crops expressed as fractions of the original image size.
    internal static IReadOnlyDictionary<string, ProductImage> Images { get; } =
        new Dictionary<string, ProductImage>(StringComparer.OrdinalIgnoreCase)
    {
        ["Redmi Buds 3"] = new(
            "https://i01.appmifile.com/v1/MI_18455B3E4DA706226CF7535A58E875F0267/pms_1666842286.09448304.png", new Rect(0.2487, 0.1275, 0.5038, 0.745)),
        ["Redmi Buds 3 Lite"] = new(
            "https://i01.appmifile.com/v1/MI_18455B3E4DA706226CF7535A58E875F0267/pms_1666841110.14346307.png", new Rect(0.176, 0.169, 0.646, 0.675)),
        ["Redmi Buds 3 Pro"] = new(
            "https://i01.appmifile.com/v1/MI_18455B3E4DA706226CF7535A58E875F0267/pms_1666842127.11379990.png", new Rect(0.2056, 0.0963, 0.5906, 0.8087)),
        ["Redmi Buds 4"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/196725e1a4d4ad3320e6b4f794c03ee5-white.png", new Rect(0.2269, 0.0741, 0.5491, 0.9155)),
        ["Redmi Buds 4 Lite"] = new(
            "https://i02.appmifile.com/809_operator_sg/29/03/2023/747098d1eea953f17c035ca64dada7d7.png", new Rect(0, 0.1062, 1, 0.7875)),
        ["Redmi Buds 4 Pro"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/e688c1ee0aa9a288b4d13d2bb1946bab-black.png", new Rect(0.1337, 0.0983, 0.7337, 0.8759)),
        ["Redmi Buds 4 Active"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/c6d960ba46208125c07ab53e46e3fbcc-black.png", new Rect(0.1709, 0.0879, 0.6581, 0.9086)),
        ["Redmi Buds 5"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/74779914e6f8265aafc5602547105f4e.png", new Rect(0.2523, 0.0414, 0.5081, 0.9431)),
        ["Redmi Buds 5 Pro"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/645680cd46d75c8000e64c7e8e3db719-white.png", new Rect(0.1605, 0.0931, 0.6779, 0.8948)),
        ["Redmi Buds 6"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/O77gl_%E9%A6%96%E9%A1%B5_%E7%99%BD%E8%89%B2.png", new Rect(0.257, 0.0103, 0.4849, 0.9828)),
        ["Redmi Buds 6 Active"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/N79%E8%93%9D.png", new Rect(0.3176, 0.1187, 0.3611, 0.7462)),
        ["Redmi Buds 6 Lite"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/%E9%BB%91%E8%89%B2.png", new Rect(0.1895, 0.0517, 0.6151, 0.9448)),
        ["Redmi Buds 6 Play"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/%E5%9B%BD%E9%99%85%E9%BB%91.png", new Rect(0.2756, 0.0241, 0.4488, 0.9603)),
        ["Redmi Buds 6 Pro"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/O76_%E5%9B%BD%E9%99%85%E7%99%BD%E8%89%B2.png", new Rect(0.1849, 0.1155, 0.636, 0.8707)),
        ["Redmi Buds 8"] = new(
            "https://i02.appmifile.com/630_operator_sg/08/05/2026/c00a4b165966f00053851ded381a7d19.png", new Rect(0.34, 0, 0.3225, 1)),
        ["Redmi Buds 8 Active"] = new(
            "https://cdn.alsgp0.fds.api.mi-img.com/static-files/tws_icon/APP%E8%AE%BE%E7%BD%AE%E9%A1%B5%E4%B8%BB%E9%A1%B5-%E7%99%BD.png", new Rect(0.2046, 0.0712, 0.5907, 0.855)),
        ["Redmi Buds 8 Lite"] = new(
            "https://i02.appmifile.com/249_operatorx_operatorx_xm/05/01/2026/0decc61ecd6fefe2b02f1bc5caa341d7.png", new Rect(0.2406, 0.1594, 0.5194, 0.6819)),
        ["Redmi Buds 8 Pro"] = new(
            "https://cdn.alsgp0.fds.api.mi-img.com/static-files/tws_icon/%E9%A6%96%E9%A1%B5%E8%AE%BE%E5%A4%87%E5%9B%BE-%E7%99%BD.png", new Rect(0.1491, 0.0563, 0.687, 0.8538)),
        ["Xiaomi Buds 3"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/e182de8e5cefafe4f910885d5029bb26-white.png", new Rect(0.164, 0.1088, 0.6721, 0.886)),
        ["Xiaomi Buds 3 Star Wars"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/765774863db308b19b896ebb8fbd95c7.png", new Rect(0.1616, 0.1, 0.6756, 0.8948)),
        ["Xiaomi Buds 3T Pro"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/8a3e6be028134597fb58420205179a13-black.png", new Rect(0.1267, 0.1088, 0.7465, 0.8826)),
        ["Xiaomi Buds 4"] = new(
            "https://cdn.cnbj1.fds.api.mi-img.com/product-images/xiaomibuds4teqz85/banner_1.jpg", new Rect(0.2602, 0, 0.4797, 1)),
        ["Xiaomi Buds 4 Pro"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/c0b1a2503b5378aee27081219fc31479-golden.png", new Rect(0.1733, 0, 0.6535, 1)),
        ["Xiaomi Buds 5"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/N75_0611_%E5%9B%BD%E9%99%85%E7%99%BD.png", new Rect(0.2267, 0.0132, 0.5465, 0.9693)),
        ["Xiaomi Buds 5 Pro"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/O71btg_%E9%A6%96%E9%A1%B5%E8%AE%BE%E5%A4%87%E5%9B%BE__%E7%99%BD%E8%89%B2.png", new Rect(0.1779, 0.0102, 0.643, 0.9781)),
        ["Xiaomi Buds 5 Pro Wi-Fi"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/O71g_%E9%A6%96%E9%A1%B5%E8%AE%BE%E5%A4%87%E5%9B%BE__%E9%BB%91%E8%89%B2.png", new Rect(0.1802, 0.0073, 0.6442, 0.981)),
        ["Xiaomi Buds 6"] = new(
            "https://i02.appmifile.com/984_operatorx_operatorx_opx/13/05/2026/3e521e3c0bc36fd7b25e3a8e65c69929.png", new Rect(0.23, 0.1906, 0.5425, 0.6188)),
        ["Xiaomi Clip"] = new(
            "https://i02.appmifile.com/mi-com-product/fly-birds/xiaomi-clip/pc/icon-screen03-4.png", new Rect(0.104, 0.151, 0.282, 0.511)),
        ["Xiaomi OpenWear Stereo"] = new(
            "https://cdn.awsde0-fusion.fds.api.mi-img.com/static-files/tws_icon/N74A%20%E9%A6%99%E6%A7%9F%E9%87%91.png", new Rect(0.1023, 0.0845, 0.7767, 0.8534)),
        ["Xiaomi OpenWear Stereo Pro"] = new(
            "https://cdn.alsgp0.fds.api.mi-img.com/static-files/tws_icon/O74%20APP%E4%B8%BB%E9%A1%B5%20%E9%94%96%E8%89%B2-%E5%9B%BD%E9%99%85.png", new Rect(0.3185, 0.0963, 0.363, 0.8712)),
    };
}

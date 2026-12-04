# UI Shader 使用说明

## 创建的Shader文件

本目录包含3个支持Unity UI Mask遮罩的自定义Shader：

### 1. **UIHighlightWithMaskSupport.shader** - 高亮Shader
**用途：** 为UI元素添加高亮效果，同时支持Mask遮罩

**Properties：**
- `Highlight Color` - 高亮颜色（默认黄色）
- `Highlight Intensity` - 高亮强度（0-2）

**使用示例：**
```csharp
// 运行时创建材质
Material highlightMaterial = new Material(Shader.Find("Custom/UI/UIHighlightWithMaskSupport"));
highlightMaterial.SetColor("_HighlightColor", Color.yellow);
highlightMaterial.SetFloat("_HighlightIntensity", 0.8f);

// 应用到Image组件
image.material = highlightMaterial;
```

---

### 2. **UIBasicWithMaskSupport.shader** - 基础Shader
**用途：** 替代Unity默认的UI/Default Shader，完全兼容但支持自定义

**特点：**
- 与Unity内置UI/Default完全相同的功能
- 支持Mask遮罩
- 支持透明度、颜色混合
- 支持Sprite Atlas

**使用示例：**
```csharp
// 创建基础材质
Material basicMaterial = new Material(Shader.Find("Custom/UI/UIBasicWithMaskSupport"));
basicMaterial.SetColor("_Color", Color.red);

// 应用到Image组件
image.material = basicMaterial;
```

---

### 3. **UIOutlineWithMaskSupport.shader** - 描边Shader
**用途：** 为UI元素添加描边/轮廓效果，同时支持Mask遮罩

**Properties：**
- `Outline Color` - 描边颜色（默认黄色）
- `Outline Width` - 描边宽度（0-10）
- `Outline Strength` - 描边强度（0-1）

**使用示例：**
```csharp
// 创建描边材质
Material outlineMaterial = new Material(Shader.Find("Custom/UI/UIOutlineWithMaskSupport"));
outlineMaterial.SetColor("_OutlineColor", Color.cyan);
outlineMaterial.SetFloat("_OutlineWidth", 3);
outlineMaterial.SetFloat("_OutlineStrength", 0.7f);

// 应用到Image组件
image.material = outlineMaterial;
```

---

## 关键技术说明

### Stencil Buffer配置
所有Shader都包含以下Stencil配置，这是支持Mask的关键：

```hlsl
Stencil
{
    Ref [_Stencil]           // 参考值
    Comp [_StencilComp]       // 比较函数
    Pass [_StencilOp]         // 通过操作
    ReadMask [_StencilReadMask]   // 读取掩码
    WriteMask [_StencilWriteMask] // 写入掩码
}
```

**工作原理：**
1. Mask组件设置Stencil值为特定值（如1）
2. Shader检查Stencil值，只渲染匹配的区域
3. 超出Mask范围的像素被裁剪

---

## Unity Editor中使用

### 方法1：通过Inspector设置
1. 选择UI Image组件
2. 在Material属性中点击"点选"圆点
3. 创建新材质，选择上述任意Shader
4. 调整Shader参数

### 方法2：代码动态创建
```csharp
using UnityEngine;
using UnityEngine.UI;

public class UIHighlighter : MonoBehaviour
{
    public Image targetImage;
    public Color highlightColor = Color.yellow;

    void Start()
    {
        // 创建高亮材质
        Material material = new Material(Shader.Find("Custom/UI/UIHighlightWithMaskSupport"));
        material.SetColor("_HighlightColor", highlightColor);
        material.SetFloat("_HighlightIntensity", 1.0f);

        // 应用材质
        targetImage.material = material;
    }
}
```

---

## 常见问题

### Q1: 为什么我的自定义Shader不支持Mask？
**A:** Shader缺少Stencil Buffer配置。参考上述Shader添加Stencil块。

### Q2: 高亮效果不明显怎么办？
**A:** 调整`Highlight Intensity`参数，建议值0.5-1.5

### Q3: 如何切换回默认材质？
**A:** 将Image的Material设置为None，会自动使用默认材质

### Q4: 性能如何？
**A:** 这些Shader经过优化，性能与Unity内置Shader相当。描边Shader略高，建议谨慎使用。

### Q5: 支持Text组件吗？
**A:** 支持，但Text组件建议使用Unity自带的Outline组件，性能更好。

---

## 推荐使用场景

| Shader | 适用场景 | 性能 |
|--------|---------|------|
| UIBasicWithMaskSupport | 所有UI元素的默认选择 | ⭐⭐⭐⭐⭐ |
| UIHighlightWithMaskSupport | 需要高亮、发光效果 | ⭐⭐⭐⭐ |
| UIOutlineWithMaskSupport | 需要描边、轮廓效果 | ⭐⭐⭐ |

---

## 注意事项

1. ✅ **所有Shader都支持Mask遮罩**
2. ✅ **支持RectTransform裁剪（RectMask2D）**
3. ✅ **支持透明度和混合模式**
4. ⚠️ **避免频繁创建和销毁Material，建议缓存复用**
5. ⚠️ **描边Shader在某些复杂Sprite上可能效果不佳**

---

## 测试代码

完整的测试脚本示例：

```csharp
using UnityEngine;
using UnityEngine.UI;

public class UIShaderTest : MonoBehaviour
{
    public Image testImage;
    private Material highlightMaterial;
    private Material outlineMaterial;

    void Start()
    {
        // 测试高亮
        TestHighlight();
    }

    void TestHighlight()
    {
        highlightMaterial = new Material(Shader.Find("Custom/UI/UIHighlightWithMaskSupport"));
        highlightMaterial.SetColor("_HighlightColor", Color.yellow);
        highlightMaterial.SetFloat("_HighlightIntensity", 1.0f);
        testImage.material = highlightMaterial;
    }

    void TestOutline()
    {
        outlineMaterial = new Material(Shader.Find("Custom/UI/UIOutlineWithMaskSupport"));
        outlineMaterial.SetColor("_OutlineColor", Color.cyan);
        outlineMaterial.SetFloat("_OutlineWidth", 3);
        outlineMaterial.SetFloat("_OutlineStrength", 0.7f);
        testImage.material = outlineMaterial;
    }

    void OnDestroy()
    {
        // 清理材质
        if (highlightMaterial) Destroy(highlightMaterial);
        if (outlineMaterial) Destroy(outlineMaterial);
    }
}
```

---

**创建日期：** 2026-05-03
**版本：** 1.0
**Unity版本：** 2019.4+

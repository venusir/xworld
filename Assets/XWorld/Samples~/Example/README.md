# 示例

本目录存放可经 Package Manager 的 **Samples** 页签导入的示例。`Samples~` 末尾的 `~` 让 Unity 不导入它。

放入示例资源后，需在 `package.json` 的 `samples` 数组登记，示例才会出现在页签里：

````json
"samples": [
  {
    "displayName": "XWorld 示例",
    "description": "示例说明。",
    "path": "Samples~/Example"
  }
]
````

未登记的目录不会显示在 Samples 页签，但会随包分发。

I was confused at first too, so here is how it all works:
- you define Theme inside "/Themes/Definitions/<theme_name>.axaml"
- you register that new Theme inside "/Themes/Registry.cs"

Then:
1) application starts at "App.axaml"
2) inside it "current theme" value is read
3) based on "current theme" value the app reads data from "/Themes/Definitions/<selected_theme>.axaml"
4) dedicated 'styles' file for view reads values from that theme, e.g.: 
4.1) in "*.axaml" theme there is a line containing dynamic resource: 
     `<SolidColorBrush x:Key="WindowBackground">#FF0000</SolidColorBrush>`
4.2) this line is read by styles file using 'x:Key' value:
`
<Style Selector="Window">
    <Setter Property="Background" Value="{DynamicResource WindowBackground}"/>
</Style>
`
5) when the application is rendered - you get that desired color for set elements.

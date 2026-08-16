I was confused at first too, so here is how it all works:
- you define Theme inside "/Themes/Definitions/<theme_name>.axaml"
- you register that new Theme inside "/Themes/Registry.cs"

Then:
1) application starts at "App.axaml"
2) application reads 'styles' file 
3) application reads 'current theme' value
4) based on 'current theme' value the app reads data from "/Themes/Definitions/<selected_theme>.axaml"
5) values from 'current theme' is automatically applied to application because of "DynamicResource" use inside 'styles'

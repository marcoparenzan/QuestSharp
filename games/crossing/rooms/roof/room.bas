Dim r = Story.Room("roof")
r.Title = "Roof"
r.Description = "Rain, neon and the whole city. You made it."
r.Background("scenes/street.png")
r.Player(40, 95, 34)

Function OnEnter(g, from)
    g.Win("*** You are on the roof ***")
End Function

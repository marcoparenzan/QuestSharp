Dim r = Story.Room("hall")
r.Title = "Hall"
r.Description = "A cramped hall. To the east, a service shaft with a ladder that is not there any more."
r.Exit("east", "shaft")
r.Contains("fuse")
r.Background("scenes/apartment.png")
r.Player(55, 95, 36)

--!nonstrict
-- Pequeñas ayudas para crear interfaz por código.
local UI = {}

function UI.new(class, props, children)
	local o = Instance.new(class)
	for k, v in pairs(props or {}) do
		if k ~= "Parent" then
			o[k] = v
		end
	end
	for _, c in ipairs(children or {}) do
		c.Parent = o
	end
	if props and props.Parent then
		o.Parent = props.Parent
	end
	return o
end

function UI.corner(r)
	return UI.new("UICorner", { CornerRadius = UDim.new(0, r or 10) })
end
function UI.pad(p)
	return UI.new("UIPadding", {
		PaddingLeft = UDim.new(0, p), PaddingRight = UDim.new(0, p), PaddingTop = UDim.new(0, p), PaddingBottom = UDim.new(0, p),
	})
end
function UI.stroke(c, t)
	return UI.new("UIStroke", { Color = c or Color3.new(1, 1, 1), Thickness = t or 1, Transparency = 0.7, ApplyStrokeMode = Enum.ApplyStrokeMode.Border })
end

UI.DARK = Color3.fromRGB(28, 36, 40)
UI.TEXT = Color3.fromRGB(240, 242, 238)
UI.MUTED = Color3.fromRGB(168, 178, 172)
UI.ACCENT = Color3.fromRGB(255, 205, 74)
UI.FONT = Enum.Font.GothamMedium
UI.BOLD = Enum.Font.GothamBold

function UI.panel(props, children)
	local p = UI.new("Frame", props, children)
	p.BackgroundColor3 = props.BackgroundColor3 or UI.DARK
	p.BackgroundTransparency = props.BackgroundTransparency or 0.18
	p.BorderSizePixel = 0
	UI.corner(12).Parent = p
	return p
end

function UI.label(text, props)
	local l = UI.new("TextLabel", props)
	l.Text = text
	l.BackgroundTransparency = 1
	l.TextColor3 = props and props.TextColor3 or UI.TEXT
	l.Font = props and props.Font or UI.FONT
	l.TextSize = props and props.TextSize or 16
	l.TextXAlignment = props and props.TextXAlignment or Enum.TextXAlignment.Left
	l.TextWrapped = true
	return l
end

function UI.button(text, props, onClick)
	local b = UI.new("TextButton", props)
	b.Text = text
	b.AutoButtonColor = true
	b.BackgroundColor3 = props and props.BackgroundColor3 or Color3.fromRGB(52, 64, 70)
	b.TextColor3 = props and props.TextColor3 or UI.TEXT
	b.Font = UI.BOLD
	b.TextSize = props and props.TextSize or 16
	b.BorderSizePixel = 0
	UI.corner(10).Parent = b
	if onClick then
		b.Activated:Connect(onClick)
	end
	return b
end

return UI
